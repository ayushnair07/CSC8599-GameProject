# Newcastle University AR Quest

Newcastle University AR Quest is an Android location-based campus exploration application built with Unity, Mapbox, Firebase, and AR Foundation.

## Project setup

- Unity version: **Unity 6.3 LTS (`6000.3.15f1`)**
- Main scene: `Assets/Scenes/AR_Quest.unity`
- Android is the intended deployment platform.
- Camera and location permissions should be allowed on the Android device.

Open `Assets/Scenes/AR_Quest.unity` before entering Play Mode or creating a build.

### Mapbox Input System bug

This is a known Mapbox SDK issue. When the Unity Input System package is installed, Mapbox turns on `MAPBOX_NEW_INPUT_SYSTEM` but `MapboxExamples.asmdef` does not reference `Unity.InputSystem`, which causes `CS0234` errors on `PointerInput.cs`. Clearing `Library` re-downloads the broken package from GitHub, so the error comes back.

**Manual fix used in this project:** Mapbox is kept locally under `Packages/com.mapbox.sdk` (see `Packages/manifest.json` → `file:com.mapbox.sdk`), and `Unity.InputSystem` was added to `Packages/com.mapbox.sdk/Runtime/Mapbox/Example/MapboxExamples.asmdef`. That stops the bug from returning after `Library` is deleted. The unused Mapbox iOS plugin folder was also removed so Git on Windows does not hit “Filename too long” errors; Android builds are unaffected.

## Key configuration

### Email verification

Email verification is enabled by default.

To disable it temporarily:

1. Open `Assets/Scenes/AR_Quest.unity`.
2. In the Hierarchy, select **Scripts > Firebase Auth**.
3. In the **Firebase Auth Manager** component, clear **Require Email Verification**.
4. Enable it again for the normal account flow.

This setting only skips the verification-link requirement. New account registration remains restricted to `@newcastle.ac.uk` and `@ncl.ac.uk` addresses.

### Development debug tools, FPS, and GPS override

To enable the built-in test tools:

1. Open **File > Build Profiles**.
2. Select the Android profile.
3. Enable **Development Build**.
4. Build and install the application.

A development build automatically displays:

- an averaged FPS counter;
- whether GPS is using the device or an override;
- a **GPS Test** button;
- a list of quest locations that can replace the phone's real GPS position.

Select a quest in **GPS Test** to simulate being at that location. Select **Use Device GPS** to return to the real device position.

Create a normal build with **Development Build** cleared to remove the debug interface and location override.

### Testing location in the Unity Editor

The Editor does not use the computer's real GPS. Select **Scripts > GPS Manager** and edit:

- **Test Latitude**
- **Test Longitude**

The defaults point to central Newcastle (`54.9783`, `-1.6178`). These coordinates are used only in the Editor; normal Android builds use device GPS unless the development-build override is selected.

For AR preview in the Editor, the project uses Unity XR Simulation on Standalone. Device AR testing should still be done on an Android phone with ARCore.

### Internet and location monitoring

The **SystemStatusMonitor** GameObject in `AR_Quest.unity` monitors Android device status. It is enabled by default.

These checks deliberately do not run in the Unity Editor. Test them in an Android build by disabling Wi-Fi/mobile data or device Location.

## Editable content

### Quest locations and completion radius

`Assets/_Project/Data/Quests/QuestDatabase.asset`

Each quest contains its campus coordinates and **Trigger Radius Metres**. The development GPS panel reads this same database, so changing a quest here also changes the location offered by the debug panel.

### AR photo models

`Assets/Resources/AR/ARPhotoModelCatalog.asset`

Each entry supports:

- display name;
- picker thumbnail;
- 3D model prefab;
- target real-world height;
- scale adjustment;
- rotation offset.

The AR selector always provides a separate **None** choice. A model is placed only after an AR plane is detected and the user taps that plane.

### Game audio

`Assets/Resources/Audio/GameAudioCatalog.asset`

Audio clips and master volume are configured centrally in this asset.

### Frame-rate behavior

No manual frame-rate switch is required. The application requests the refresh rate reported by the device, with a 60 FPS fallback when no rate is reported.

The actual measured frame rate depends on the Android device and workload and is shown in development builds.

## Normal build checklist

- enable **Require Email Verification**;
- leave the **SystemStatusMonitor** GameObject active;
- enable **Monitor Internet** and **Monitor Location**;
- clear **Development Build**;
- verify that `AR_Quest.unity` is the enabled build scene;
- verify Android camera and location permissions.

