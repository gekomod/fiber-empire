# Fiber Empire

**Fiber Empire** is a third-person 3D telecom-company simulator for Android, built with Godot 4.4.1.

The game is set in a stylized Polish village. You play as a field technician and grow a small internet provider into a regional fiber operator.

## Playable prototype

- Third-person player controller and follow camera.
- Android touch joystick, sprint, climb and interaction controls.
- Procedurally generated village street, houses, trees, utility poles and overhead lines.
- FiberNet service van and telecom worksite props.
- Pole installation mission with proximity checks and three work stages.
- First residential FTTH connection with ONT installation and activation.
- Repeatable four-stage FTTH contracts: prepare a distribution cabinet port, splice fibers in a pole-mounted closure, install the customer ONT, then test/activate service and collect the reward.
- Company management panel with persistent finances, passive subscriber revenue, buildable FTTH cabinets, staff hiring and fleet upgrades.
- Buildable FiberNet headquarters with OLT server racks; OLT upgrades increase subscriber capacity and recurring revenue.
- Contract rewards scale with employee and fleet upgrades; company assets and progress are saved locally.
- Collision geometry for the ground, roads and buildings.

## Android Release build

The GitHub Actions workflow exports a **signed, optimized Android Release APK** for ARM64. Distribution is currently direct through GitHub Releases; Google Play is not used.

- Push to `main`: builds a Release APK artifact for testing.
- Push a tag such as `v0.3.0`: builds the APK and publishes a GitHub Release containing `FiberEmpire-release.apk` and `update.json`.
- Manual run: **Actions → Android Release APK → Run workflow**.
- The workflow assigns an increasing Android `versionCode` and a release `versionName`; the update metadata identifies the package and matching release.

Install the APK from the GitHub Release on an Android ARM64 device. For later versions, download the newer APK and open it on the device: Android should offer an update over the installed app, without uninstalling it or clearing its local save. This requires the same package ID (`com.gekomod.fiberempire`) and the exact same signing keystore for every release. Never uninstall the old app as a routine update step.

### Important: signing key

The release keystore must remain the same for every update. Never commit it to the repository or regenerate it for each build. Store it in GitHub Actions repository secrets as described below. GitHub Secrets hold the signing key securely; the APK itself is signed during the build. Back up the original JKS and passwords securely offline. Losing the key means future APKs cannot update installations signed with it.

### One-time signing setup

The release keystore must remain the same for every update. Never commit it to the repository or regenerate it for each build.

Create a long-lived keystore on a trusted machine:

```bash
keytool -genkeypair -v \
  -keystore fiber-empire-release.jks \
  -storetype JKS \
  -alias fiberempire \
  -keyalg RSA -keysize 2048 -validity 10000
```

Use the same password for the keystore and key. Back up the JKS file and password securely. Then configure these GitHub Actions repository secrets:

| Secret | Value |
|---|---|
| `ANDROID_RELEASE_KEYSTORE_BASE64` | Base64 encoding of the JKS file |
| `ANDROID_RELEASE_KEY_ALIAS` | `fiberempire` |
| `ANDROID_RELEASE_KEY_PASSWORD` | Keystore/key password |

On Linux, set the Base64 secret with GitHub CLI:

```bash
base64 -w0 fiber-empire-release.jks | gh secret set ANDROID_RELEASE_KEYSTORE_BASE64
gh secret set ANDROID_RELEASE_KEY_ALIAS
gh secret set ANDROID_RELEASE_KEY_PASSWORD
```

The last two commands prompt for their values. Keep a secure offline backup of the keystore. Losing it prevents signing compatible updates.

## Local development

Open `project.godot` in Godot 4.4.1. Install the matching export templates and configure Android SDK and Java SDK paths in Editor Settings.

## Current controls

- Desktop: WASD / arrow keys to move; mouse drag to rotate the camera.
- Android: left virtual joystick to move; drag the right side to rotate the camera.
- Sprint: **BIEG**.
- Interact: **INTERAKCJA** near the highlighted worksite or customer house.
- New contracts: **NOWE ZLECENIE** after completing the introductory job.
- Climb: **WSPINAJ SIĘ** near the highlighted pole.

## Roadmap

1. Proper character rig and walking / running / climbing animations.
2. Safe pole climbing, safety equipment and overhead cable installation sequence.
3. Trench digging, HDPE ducts and underground fiber construction.
4. Fiber splicing, closures, splitters, OLT/ONT and customer activations.
5. Drivable service vans, excavators and bucket trucks.
6. Expandable company economy: contracts, recurring subscriber revenue, buildable distribution cabinets, employees, fleet upgrades, headquarters, OLT capacity and regional expansion.
7. Richer Polish towns, day/night cycle, weather and sound.
8. Contract board with varied construction, repair and maintenance jobs.
9. Fiber distribution cabinets, splitters, splicing workflow and network signal testing.
