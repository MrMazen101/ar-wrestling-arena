using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Presentation demo. It needs no webcam and no Vuforia: a virtual camera looks at a
/// virtual card, and this script calls the same methods that Vuforia calls in the real app.
/// </summary>
public class DemoMode : MonoBehaviour
{
    public ARTrackingController tracking;
    public UIController ui;
    public Transform imageTarget;       // the virtual card and the arena are its children
    public Camera demoCamera;
    public Text caption;
    public GameObject captionBox;
    public ArenaInteraction interaction;
    public Transform arenaRoot;
    public RectTransform tapMarker;     // white circle that shows where the demo taps

    public const float Length = 75f;    // seconds

    private void Start() { StartCoroutine(Run()); }

    // The camera flies slowly around the card.
    private void LateUpdate()
    {
        float t = Time.timeSinceLevelLoad;
        float angle = Mathf.Sin(t * 0.22f) * 24f;
        float closer = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(6f, 10f, t)) - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(49f, 53f, t));
        float distance = Mathf.Lerp(0.62f, 0.47f, closer), height = Mathf.Lerp(34f, 26f, closer);
        Vector3 look = new Vector3(0f, 0.018f, -0.02f);
        // Close-up while the wrestler shows his moves.
        float zoom = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(11f, 12.4f, t)) - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(25.6f, 27f, t));
        distance = Mathf.Lerp(distance, 0.31f, zoom);
        height = Mathf.Lerp(height, 17f, zoom);
        look = Vector3.Lerp(look, new Vector3(0f, 0.033f, -0.03f), zoom);
        angle *= Mathf.Lerp(1f, 0.6f, zoom);
        demoCamera.transform.position = look + Quaternion.Euler(height, angle, 0f) * Vector3.back * distance;
        demoCamera.transform.LookAt(look);
    }

    private IEnumerator Run()
    {
        yield return null;
        Status(false);
        Say("DEMO: a virtual camera looks at the printed card");
        yield return new WaitForSeconds(2.5f);
        interaction.wrestler.pauseBetweenMoves = 60f;   // he waits for the buttons, so the captions match
        Found();
        Say("Card found: the entrance sequence starts (Coroutine)");
        yield return new WaitForSeconds(4f);
        Say("Spotlights, smoke, sparks and the name reveal");
        yield return new WaitForSeconds(5f);

        Say("NILE FALCON, an original 3D wrestler. ACTION: backflip"); Press(ui.actionButton);
        yield return new WaitForSeconds(3f);
        Say("ACTION: he flexes for the crowd"); Press(ui.actionButton);
        yield return new WaitForSeconds(3.5f);
        Say("ACTION: victory jump"); Press(ui.actionButton);
        yield return new WaitForSeconds(3.2f);
        Say("TAP him: he runs across the ring and flexes");
        yield return Tap(new Vector3(0.05f, 0.62f, -0.45f));
        yield return new WaitForSeconds(3.2f);
        interaction.wrestler.pauseBetweenMoves = 1.1f;
        Say("TAP the champion: the display spins and the card opens");
        yield return Tap(new Vector3(0f, 0.98f, 0.14f));
        yield return new WaitForSeconds(2f);
        captionBox.SetActive(false);        // do not cover the photo credit on the card
        yield return new WaitForSeconds(3f);
        captionBox.SetActive(true);
        Press(ui.closeButton);
        yield return new WaitForSeconds(0.8f);
        Say("TAP the audience: a stadium wave");
        yield return Tap(new Vector3(1.14f, 0.35f, -0.3f));
        yield return new WaitForSeconds(3.6f);
        Say("TAP the stage: fireworks");
        yield return Tap(new Vector3(0.75f, 0.35f, 0.85f));
        yield return new WaitForSeconds(3.2f);
        Say("TAP the ring: the bell rings, the ropes shake, the referee reacts");
        yield return Tap(new Vector3(-0.42f, 0.27f, -0.55f));
        yield return new WaitForSeconds(3.8f);
        Say("CHEER button"); Press(ui.cheerButton);
        yield return new WaitForSeconds(3f);
        Say("LIGHTS: calm mode and show mode"); Press(ui.lightsButton);
        yield return new WaitForSeconds(2.5f);
        Press(ui.lightsButton);
        yield return new WaitForSeconds(1.5f);
        Say("SIZE + and SIZE -"); Press(ui.biggerButton);
        yield return new WaitForSeconds(1f);
        Press(ui.smallerButton);
        yield return new WaitForSeconds(1.5f);

        Say("The arena is a child of ImageTarget, so it follows the card");
        yield return MoveCard(Vector3.zero, new Vector3(0.05f, 0f, 0f), 0f, 28f, 1.6f);
        yield return MoveCard(new Vector3(0.05f, 0f, 0f), new Vector3(-0.05f, 0f, 0f), 28f, -24f, 2.2f);
        yield return MoveCard(new Vector3(-0.05f, 0f, 0f), Vector3.zero, -24f, 0f, 1.4f);

        Say("Card lost: the arena and the sound stop");
        yield return MoveCard(Vector3.zero, new Vector3(-0.75f, 0f, 0f), 0f, 0f, 0.8f);
        Lost();
        yield return new WaitForSeconds(2.2f);
        Say("Card found again: it resumes without replaying the entrance");
        yield return MoveCard(new Vector3(-0.75f, 0f, 0f), Vector3.zero, 0f, 0f, 0.8f);
        Found();
        yield return new WaitForSeconds(4f);
        Say("JOHN CENA AR  -  Unity + Vuforia Engine  -  Photo: Miguel Discart, CC BY-SA 2.0");
    }

    private void Found() { tracking.HandleTargetFound(); Status(true); }
    private void Lost() { tracking.HandleTargetLost(); Status(false); }

    // Never pretend: the status bar says clearly that this is a demo.
    private void Status(bool found) { ui.statusText.text = found ? "DEMO MODE — CARD FOUND" : "DEMO MODE — WAITING FOR CARD"; }
    private void Say(string text) { caption.text = text; }

    // Presses a real UI button, including its colour change.
    private void Press(Button button)
    {
        ExecuteEvents.Execute(button.gameObject, new BaseEventData(EventSystem.current), ExecuteEvents.submitHandler);
    }

    // Shows a circle at the point and sends the same tap that a finger would send.
    private IEnumerator Tap(Vector3 arenaPoint)
    {
        Vector3 world = arenaRoot.TransformPoint(arenaPoint);
        for (float t = 0f; t < 0.7f; t += Time.deltaTime)
        {
            tapMarker.gameObject.SetActive(true);
            tapMarker.anchorMin = tapMarker.anchorMax = demoCamera.WorldToViewportPoint(world);
            tapMarker.localScale = Vector3.one * Mathf.Lerp(2.2f, 0.8f, t / 0.7f);
            yield return null;
        }
        interaction.HandleTap(demoCamera.WorldToScreenPoint(world));
        yield return new WaitForSeconds(0.2f);
        tapMarker.gameObject.SetActive(false);
    }

    private IEnumerator MoveCard(Vector3 from, Vector3 to, float fromAngle, float toAngle, float seconds)
    {
        for (float t = 0f; t < seconds; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / seconds);
            imageTarget.localPosition = Vector3.Lerp(from, to, k);
            imageTarget.localRotation = Quaternion.Euler(0f, Mathf.Lerp(fromAngle, toAngle, k), 0f);
            yield return null;
        }
        imageTarget.localPosition = to;
        imageTarget.localRotation = Quaternion.Euler(0f, toAngle, 0f);
    }
}
