# AR Wrestling Arena

An augmented reality experience built with Unity and Vuforia Engine. Point the camera at a printed card, and a miniature wrestling arena comes to life on top of it.

![The arena appears on the printed card, the entrance plays, and the wrestler performs](docs/demo.gif)

*Demo mode in Unity, with a virtual camera and card. Photo of John Cena: Miguel Discart, [CC BY-SA 2.0](ASSET_CREDITS.md), cropped with the background removed.*

## Features
- Marker-based AR with a Vuforia image target rated 5 of 5 stars
- An 8-second entrance sequence with lights, smoke, sparks, confetti and sound
- NILE FALCON, an original 3D wrestler animated in code: backflip, flex, jump, run and dive
- 141 animated spectators drawn with GPU instancing
- Touch interaction with the wrestler, the ring, the stage and the audience
- Android support (ARM64, IL2CPP)

**Built with:** Unity 6000.6.3f1, Vuforia Engine 11.4.4, C#, Built-in Render Pipeline

> University student project. The app is themed around John Cena and is not affiliated with or endorsed by John Cena or WWE. See [ASSET_CREDITS.md](ASSET_CREDITS.md).
> Card tracking with a real camera and the build on a real phone have not been tested yet. See [BUILD_AND_TEST_REPORT.md](BUILD_AND_TEST_REPORT.md).

## Open the project
0. Download the Vuforia Engine 11.4.4 package for Unity from developer.vuforia.com and put `com.ptc.vuforia.engine-11.4.4.tgz` in `AR_JohnCena/Packages/`. It is not in this repository, because of its size and license.
1. Add the `AR_JohnCena` folder in Unity Hub. Use Unity 6000.6.3f1 with Android Build Support.
2. Create a free Basic license at developer.vuforia.com and paste it in **Window > Vuforia Configuration > App License Key**. The key is left out of this repository on purpose. Do not commit it.
3. Open `Assets/_Project/Scenes/ARJohnCenaScene.unity`.
4. Press Play and show the printed `AR_JohnCena_Target.png` (about 30 cm wide) to the webcam.

## Demo without a camera
- Play `JohnCenaAR_Demo.mp4` (75 seconds, with sound), or
- choose **Tools > AR John Cena > Play Demo (webcam off)**. The card and the camera are virtual, and the screen says DEMO MODE.

## Android
The APK is not in this repository, because it contains the Vuforia key. Build it with **Tools > AR John Cena > Build Android APK**. It needs Android 11 or newer.

## Menu: Tools > AR John Cena
- **Build Complete AR Scene** rebuilds the scene from code.
- **Apply Project Settings** sets the Android and quality settings.
- **Build Android APK** writes `Builds/JohnCenaAR.apk`.

## Controls
Drag: rotate. Pinch or mouse wheel: resize. Tap John Cena: information card. The bottom bar does the rest.

Touch also works on the arena: the wrestler (next move), the audience (stadium wave), the stage (fireworks) and the ring (bell).

## Your own entrance music
Assign a clip you have the rights to in **ImageTarget > Arena Audio Manager > Custom Entrance Music**.
