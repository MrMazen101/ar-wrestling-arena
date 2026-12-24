using UnityEngine;

/// <summary>
/// Stores the facts about John Cena and opens the information card
/// when the user taps the champion display.
/// </summary>
public class ChampionInfo : MonoBehaviour
{
    [Header("References")]
    public Camera arCamera;
    public Collider championCollider;       // invisible box around the display
    public UIController uiController;

    [Header("Facts shown on the card")]
    public string fullName = "John Felix Anthony Cena";
    public string dateOfBirth = "April 23, 1977";
    public string nationality = "American";
    public string height = "1.85 m";
    public string signatureMove = "Attitude Adjustment";
    public string submissionMove = "STF";
    public string nickname = "The Champ";
    public string catchphrase = "Never Give Up";
    [TextArea(4, 8)] public string career;

    private const float MaxRayDistance = 50f;

    /// <summary>
    /// Raycasting: send an invisible line from the camera through the touched pixel.
    /// If the first thing it hits is the champion display, open the card.
    /// </summary>
    public bool TrySelect(Vector2 screenPosition)
    {
        Ray ray = arCamera.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out RaycastHit hit, MaxRayDistance)) return false;
        if (hit.collider != championCollider) return false;
        uiController.ShowInformation();
        return true;
    }

    /// <summary>Left column of the card.</summary>
    public string GetLabels()
    {
        return "Name\nReal Name\nDate of Birth\nNationality\nHeight\nSignature Move\nSubmission Move\nNickname\nCatchphrase";
    }

    /// <summary>Right column of the card, in the same order as the labels.</summary>
    public string GetValues()
    {
        return "John Cena\n" + fullName + "\n" + dateOfBirth + "\n" + nationality + "\n" + height + "\n" +
               signatureMove + "\n" + submissionMove + "\n" + nickname + "\n" + catchphrase;
    }
}
