# Fiber Empire — Unity migration

## Working model

The project is maintained entirely through GitHub. No local computer setup is required from the project owner.

- Keep the existing Godot prototype intact while Unity is developed alongside it.
- Use the `main` branch, as requested; do not create feature branches or pull requests.
- Use GitHub Actions for validation and Android builds.
- Never claim an APK is usable until the corresponding workflow has completed successfully and the artifact/release is verified.
- Keep signing material in GitHub Actions secrets. Never commit keystores, passwords, tokens, or private keys.

## What must be preserved

The existing Godot prototype and README define the initial gameplay baseline:

- Third-person technician movement and follow camera.
- Android touch controls, sprint, climbing, and interaction.
- Introductory pole installation mission.
- Residential FTTH installation, ONT setup, and activation.
- Repeatable FTTH contracts: cabinet port preparation, pole closure splicing, customer ONT installation, service testing/activation, and reward.
- Company finances, subscriber revenue, FTTH cabinets, staff, fleet upgrades, headquarters, OLT capacity, and persistent progress.
- Polish village setting and FiberNet identity.

These are requirements to port, not a reason to copy the existing procedural visuals.

## Unity implementation direction

The Unity version is a separate project directory. It must not replace or modify the Godot project until the Unity build has been validated.

Target experience:
- Real 3D environment and authored assets, not primitive-box scenery.
- Realistic technician character with proper rig and animations.
- Detailed FTTH cabinets, fiber closures, reels, tools, vans, houses, poles, and overhead/underground infrastructure.
- Mobile-first controls with responsive HUD.
- Polish localization initially, with architecture ready for additional languages.
- Persistent save data and gameplay systems separated from presentation.

## Migration stages

1. **Repository foundation** — establish a separate Unity project layout and CI workflow without disturbing Godot.
2. **Core gameplay port** — implement player input, movement, interaction, mission state, company economy, and save data in C#.
3. **Vertical slice** — one polished Polish village worksite, one technician, one service van, one FTTH cabinet, and one complete FTTH contract.
4. **Visual production** — replace all placeholder geometry with proper models, materials, textures, lighting, and animations.
5. **Android delivery** — configure licensed Unity batch builds in GitHub Actions, produce and verify signed ARM64 APK releases.
6. **Feature parity** — port remaining contracts, staff, fleet, headquarters, OLT capacity, and regional expansion.

## CI and licensing constraints

Unity Editor is not an ordinary open-source command-line compiler. Android builds in GitHub Actions require a compatible Unity installation, Android Build Support modules, and a valid Unity licensing arrangement for the CI runner. Workflow configuration must not assume a license exists. It must fail clearly when required secrets or licensing are missing, rather than publishing a false-success build.

## Current status

- Existing Godot project remains the reference implementation.
- Unity migration plan recorded.
- Unity project scaffold and automated build pipeline are the next implementation steps.
- No Unity APK has been built or verified yet.
