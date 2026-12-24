using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

/// <summary>
/// Handles what the user does to the arena: resize, rotate, reset, lights,
/// bell and cheer. It also reads the mouse and the touchscreen.
/// </summary>
public class ArenaController : MonoBehaviour
{
    [Header("Scene references")]
    public Transform arenaRoot;
    public ARTrackingController trackingController;
    public EntranceSequence entranceSequence;
    public ArenaLighting arenaLighting;
    public ArenaAudioManager audioManager;
    public CrowdController crowdController;
    public ChampionInfo championInfo;
    public ArenaInteraction arenaInteraction;

    [Header("Size and rotation")]
    public float minimumSize = 0.5f;
    public float maximumSize = 2f;
    public float buttonSizeStep = 0.15f;
    public float wheelSizeStep = 0.08f;
    public float degreesPerPixel = 0.3f;
    [Tooltip("A press that moves less than this many pixels counts as a tap.")]
    public float tapMaxPixels = 15f;

    /// <summary>1 means the original size.</summary>
    public float CurrentSize { get; private set; } = 1f;

    private Vector3 startScale;
    private Quaternion startRotation;

    private bool pressStartedOnArena;       // false when the press began on a UI button
    private bool pressIsActive;
    private bool pressBecameDrag;
    private Vector2 pressStartPosition;
    private Vector2 lastPointerPosition;
    private float lastPinchDistance;

    // Reused objects, so we do not create garbage while the app is running.
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    private PointerEventData pointerData;

    // Remember the original transform so Reset can go back to it.
    private void Awake()
    {
        startScale = arenaRoot.localScale;
        startRotation = arenaRoot.localRotation;
    }

    private void Update()
    {
        if (!trackingController.IsArenaVisible) return;
        if (ReadPinch()) return;            // two fingers: resize only
        ReadPointer();
        ReadMouseWheel();
    }

    // ---------- Public actions used by the UI buttons ----------

    public void PrepareArena() { SetSize(CurrentSize); }
    public void MakeBigger() { SetSize(CurrentSize + buttonSizeStep); }
    public void MakeSmaller() { SetSize(CurrentSize - buttonSizeStep); }

    /// <summary>Changes the size, but keeps it between the minimum and the maximum.</summary>
    public void SetSize(float newSize)
    {
        CurrentSize = Mathf.Clamp(newSize, minimumSize, maximumSize);
        arenaRoot.localScale = startScale * CurrentSize;
        arenaLighting.SetSizeMultiplier(CurrentSize);   // light range does not scale by itself
    }

    /// <summary>Turns the arena around its own vertical axis.</summary>
    public void Rotate(float degrees) { arenaRoot.Rotate(0f, degrees, 0f, Space.Self); }

    /// <summary>Goes back to the original size and direction.</summary>
    public void ResetView()
    {
        arenaRoot.localRotation = startRotation;
        SetSize(1f);
    }

    public void ReplayEntrance() { entranceSequence.Play(); }

    public void RingBell()
    {
        audioManager.PlayBell();
        arenaInteraction.OnBell();          // ropes, referee and crowd react
    }

    public void WrestlerMove() { arenaInteraction.DoWrestlerMove(); }

    public void CheerCrowd()
    {
        audioManager.PlayCheer();
        crowdController.React(1f);
        arenaLighting.FireCameraFlashes(25);
    }

    /// <summary>Switches between moving show lights and calm lights. Returns true for show lights.</summary>
    public bool ToggleLighting()
    {
        arenaLighting.SetCinematicMode(!arenaLighting.IsCinematic);
        return arenaLighting.IsCinematic;
    }

    // ---------- Reading input (new Input System) ----------

    // Pinch: compare the distance between two fingers with the previous frame.
    private bool ReadPinch()
    {
        Touchscreen screen = Touchscreen.current;
        if (screen == null || screen.touches.Count < 2) return false;

        TouchControl first = screen.touches[0];
        TouchControl second = screen.touches[1];
        if (!first.press.isPressed || !second.press.isPressed)
        {
            lastPinchDistance = 0f;
            return false;
        }

        float distance = Vector2.Distance(first.position.ReadValue(), second.position.ReadValue());
        if (lastPinchDistance > 0f) SetSize(CurrentSize * distance / lastPinchDistance);
        lastPinchDistance = distance;
        pressIsActive = false;              // a pinch must never become a drag or a tap
        return true;
    }

    // One finger or the left mouse button: drag rotates, a short press selects.
    private void ReadPointer()
    {
        Pointer pointer = Pointer.current;  // the mouse on a PC, the finger on a phone
        if (pointer == null) return;
        Vector2 position = pointer.position.ReadValue();

        if (pointer.press.wasPressedThisFrame) BeginPress(position);
        else if (pointer.press.isPressed && pressIsActive) ContinuePress(position);
        else if (pointer.press.wasReleasedThisFrame) EndPress(position);
    }

    private void BeginPress(Vector2 position)
    {
        pressStartedOnArena = !IsOverUI(position);
        pressIsActive = true;
        pressBecameDrag = false;
        pressStartPosition = position;
        lastPointerPosition = position;
    }

    private void ContinuePress(Vector2 position)
    {
        if (!pressStartedOnArena) return;
        if (Vector2.Distance(position, pressStartPosition) > tapMaxPixels) pressBecameDrag = true;
        if (pressBecameDrag) Rotate(-(position.x - lastPointerPosition.x) * degreesPerPixel);
        lastPointerPosition = position;
    }

    private void EndPress(Vector2 position)
    {
        bool wasTap = pressIsActive && pressStartedOnArena && !pressBecameDrag;
        pressIsActive = false;
        if (wasTap) arenaInteraction.HandleTap(position);
    }

    // Mouse wheel zoom is useful in the Unity Editor.
    private void ReadMouseWheel()
    {
        if (Mouse.current == null) return;
        float wheel = Mouse.current.scroll.ReadValue().y;
        if (wheel != 0f && !IsOverUI(Mouse.current.position.ReadValue()))
            SetSize(CurrentSize + Mathf.Sign(wheel) * wheelSizeStep);
    }

    // True if a UI element is under this screen position, so the arena must ignore the press.
    private bool IsOverUI(Vector2 screenPosition)
    {
        if (EventSystem.current == null) return false;
        if (pointerData == null) pointerData = new PointerEventData(EventSystem.current);
        pointerData.position = screenPosition;
        uiHits.Clear();
        EventSystem.current.RaycastAll(pointerData, uiHits);
        return uiHits.Count > 0;
    }
}
