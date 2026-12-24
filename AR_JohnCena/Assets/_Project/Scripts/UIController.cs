using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Connects the buttons to the other scripts and updates the text on the screen.
/// It does not contain any arena logic itself.
/// </summary>
public class UIController : MonoBehaviour
{
    [Header("Other scripts")]
    public ArenaController arenaController;
    public ArenaAudioManager audioManager;
    public ChampionInfo championInfo;

    [Header("Tracking status")]
    public Text statusText;
    public Image statusDot;
    public GameObject scanHint;             // the frame in the middle of the screen
    public CanvasGroup controlPanel;
    public Color lostColor = new Color(1f, 0.77f, 0.2f);
    public Color liveColor = new Color(0.2f, 1f, 0.45f);

    [Header("Buttons")]
    public Button replayButton;
    public Button bellButton;
    public Button cheerButton;
    public Button lightsButton;
    public Button soundButton;
    public Button biggerButton;
    public Button smallerButton;
    public Button resetButton;
    public Button infoButton;
    public Button actionButton;
    public Button closeButton;

    [Header("Labels that change")]
    public Text lightsLabel;
    public Text soundLabel;
    public Image soundIcon;
    public Sprite soundOnSprite;
    public Sprite soundOffSprite;

    [Header("Information card")]
    public GameObject informationCard;
    public Text factLabels;
    public Text factValues;
    public Text careerText;

    // Fill the card and tell every button which method to call.
    private void Awake()
    {
        factLabels.text = championInfo.GetLabels();
        factValues.text = championInfo.GetValues();
        careerText.text = championInfo.career;
        informationCard.SetActive(false);

        Connect(replayButton, OnReplay);
        Connect(bellButton, arenaController.RingBell);
        Connect(cheerButton, arenaController.CheerCrowd);
        Connect(lightsButton, OnLights);
        Connect(soundButton, OnSound);
        Connect(biggerButton, arenaController.MakeBigger);
        Connect(smallerButton, arenaController.MakeSmaller);
        Connect(resetButton, arenaController.ResetView);
        Connect(infoButton, ToggleInformation);
        Connect(actionButton, arenaController.WrestlerMove);
        Connect(closeButton, HideInformation);
    }

    // Every button plays a click first and then does its own job.
    private void Connect(Button button, UnityEngine.Events.UnityAction action)
    {
        button.onClick.AddListener(audioManager.PlayButtonClick);
        button.onClick.AddListener(action);
    }

    /// <summary>Changes the top bar and locks the arena buttons while there is no target.</summary>
    public void ShowTrackingStatus(bool targetFound)
    {
        statusText.text = targetFound
            ? "TARGET DETECTED — ARENA LIVE"
            : "Point your camera at the John Cena target...";
        statusDot.color = targetFound ? liveColor : lostColor;
        scanHint.SetActive(!targetFound);
        controlPanel.interactable = targetFound;
        controlPanel.alpha = targetFound ? 1f : 0.35f;
    }

    public void ShowInformation() { informationCard.SetActive(true); }
    public void HideInformation() { informationCard.SetActive(false); }
    private void ToggleInformation() { informationCard.SetActive(!informationCard.activeSelf); }

    private void OnReplay()
    {
        HideInformation();
        lightsLabel.text = "LIGHTS: SHOW";  // the entrance always starts in show mode
        arenaController.ReplayEntrance();
    }

    private void OnLights()
    {
        bool cinematic = arenaController.ToggleLighting();
        lightsLabel.text = cinematic ? "LIGHTS: SHOW" : "LIGHTS: CALM";
    }

    private void OnSound()
    {
        bool muted = audioManager.ToggleMute();
        soundLabel.text = muted ? "SOUND: OFF" : "SOUND: ON";
        soundIcon.sprite = muted ? soundOffSprite : soundOnSprite;
    }
}
