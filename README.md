# Fiber Empire

**Fiber Empire** is a third-person 3D telecom-company simulator for Android, built with Godot 4.

## Current prototype

- Third-person character controller.
- Keyboard movement for desktop testing and touch-friendly interaction buttons.
- Procedurally generated Polish village environment.
- Telecom utility poles, overhead cable spans, service van and FTTH worksite props.
- First tutorial mission: start building a fiber route.
- Android ARM64 export preset.

## Build Android APK

Every push to `main` starts the **Android APK** GitHub Actions workflow.

1. Open the repository's **Actions** tab.
2. Select the latest **Android APK** run.
3. Download the `Fiber-Empire-Android-APK` artifact.
4. Extract the ZIP and install `FiberEmpire.apk` on an Android ARM64 device.

You can also start a build manually with **Actions → Android APK → Run workflow**.

## Local development

Open `project.godot` in Godot 4.4.1 or newer. For Android export, install the matching Godot export templates and configure the Android SDK/JDK in Editor Settings.

## Planned roadmap

1. Character animation, proper mobile joystick and camera controls.
2. Interactive pole climbing and overhead fiber installation.
3. Trenching, duct placement and underground cable construction.
4. Fiber splicing, splitters, OLT/ONT and customer activations.
5. Company management, employees, vehicles, contracts and regional expansion.
