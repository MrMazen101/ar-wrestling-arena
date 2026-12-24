# Build and test report (24 December 2026)

Unity 6000.6.3f1, Built-in Render Pipeline, Input System 1.20.0, Vuforia Engine 11.4.4.

## Passed
| Check | Evidence |
|---|---|
| C# compiler | 0 errors |
| Missing scripts, missing materials, broken shaders | 0, 0, 0 |
| Behaviour test in Play Mode | 60 of 60, see PlayModeTest.txt, with the webcam closed. Found and lost were called by the test, not by a camera |
| Vuforia license and database | Accepted. Vuforia 11.4.4 started with the webcam and created JohnCenaTarget without errors |
| Target rating | 5 of 5 stars in Vuforia Target Manager |
| ArenaRoot | Direct child of ImageTarget. All particles use local space |
| Android APK | Build succeeded, 0 errors, ARM64, IL2CPP, Android 11 or newer, version 3.0 |

## NOT tested
- Tracking of a real printed card with a camera. The card was not shown to the webcam.
- The APK on a real phone, including frame rate.
- Pinch, drag and mouse wheel by hand. The size, rotate and reset methods behind them passed.

## About the demo video
JohnCenaAR_Demo.mp4 was rendered in Unity with a virtual camera and a virtual card. It shows the real project scene, scripts and sounds, but it is not a recording of camera tracking.

## Known limits
- Start the demo with the menu Play Demo (webcam off). If you press Play in the demo scene directly, Vuforia may switch the webcam on.
- The Vuforia 11.4.4 package is not digitally signed and no official checksum was found to compare it with.
