# Fiber Empire — Unity migration

This branch is the start of the Unity 6 migration. The existing Godot project remains untouched on `main`.

## Target
- Unity 6
- Universal Render Pipeline (URP), targeting Android
- Landscape orientation
- C# gameplay architecture

## Important status
This is a migration foundation, not a completed port. The current Godot gameplay has not yet been reimplemented in C#, and the old procedural scene is not being presented as high-quality art. The Unity project needs a proper art pass with imported, licensed PBR assets, character rigging/animations, environment dressing, and a designed menu background.

## Porting order
1. Establish Unity project, URP Android settings, build validation.
2. Rebuild the main menu and settings as a responsive UI.
3. Port save data, company progression, cities, contracts and repair jobs into C# services.
4. Build the FTTH interaction loop and mobile controls.
5. Integrate production-quality environment, vehicle, cabinet, tools and technician assets.
6. Profile on Android and produce signed APK releases.

## Branch policy
Work on `unity-migration` until gameplay parity and Android builds are verified. Keep `main` as the working Godot fallback until the Unity version is demonstrably playable.
