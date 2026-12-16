# Fiber Empire

**Fiber Empire** is a third-person 3D telecom-company simulator for Android, built with Godot 4.4.1.

The game is set in a stylized Polish village. You play as a field technician and grow a small internet provider into a regional fiber operator.

## Playable prototype

- Third-person player controller with follow camera.
- Android touch joystick, sprint, climb and interaction buttons.
- Procedurally generated village street, houses, trees, utility poles and overhead lines.
- FiberNet service van and telecom worksite props.
- Pole installation mission with proximity checks and three work stages.
- Pole climbing action required to finish the overhead cable installation.
- Company money and customer count.
- Local save game for company progress and mission completion.
- Collision geometry for the ground, roads, houses and props.

## Android build

Every push to `main` starts the **Android APK** workflow.

1. Open the repository's **Actions** tab.
2. Open the newest successful **Android APK** run.
3. Download the `Fiber-Empire-Android-APK` artifact.
4. Extract the ZIP and install `FiberEmpire.apk` on an Android ARM64 device.

You can also start a build manually with **Actions → Android APK → Run workflow**.

The CI job installs Java 17, Android SDK packages and matching Godot 4.4.1 export templates, then validates and exports the project.

## Local development

Open `project.godot` in Godot 4.4.1. Install the matching export templates for Android builds. Configure the Android SDK and Java SDK paths in Editor Settings.

## Current controls

- Desktop: WASD / arrow keys to move; mouse drag to rotate the camera.
- Android: left virtual joystick to move; drag the right side to rotate the camera.
- Sprint: **BIEG**.
- Interact: **INTERAKCJA** near the highlighted pole.
- Climb: **WSPINAJ SIĘ** near the highlighted pole.

## Roadmap

1. Improve character rig and walking / running / climbing animations.
2. Add proper pole climbing, safety equipment and overhead cable installation sequence.
3. Add trench digging, HDPE ducts and underground fiber construction.
4. Add fiber splicing, closures, splitters, OLT/ONT and customer activations.
5. Add drivable service vans, excavators and bucket trucks.
6. Add employees, contracts, finances, fleet management and regional expansion.
7. Add richer Polish towns, day/night cycle, weather and sound.
