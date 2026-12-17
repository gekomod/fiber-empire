# Fiber Empire Unity project

This directory contains the parallel Unity implementation. The original Godot prototype remains at the repository root and is not modified by the Unity migration.

## Project baseline

- Unity Editor: 6000.0.38f1
- Render pipeline: Universal Render Pipeline
- Input: Unity Input System
- Camera: Cinemachine
- Content delivery: Addressables
- Target: Android

## Current implementation

The initial C# foundation includes company state, persistent JSON saves, company finances, and FTTH contract progression. Gameplay visuals and the playable scene are intentionally not represented by placeholder cubes; the vertical slice will use authored 3D assets.

## Build through GitHub Actions

The workflow is `.github/workflows/unity-android.yml`. It builds only when Unity project files change or when manually dispatched.

A valid Unity CI license must be configured as the repository secret `UNITY_LICENSE`. Depending on the license type and Unity authentication flow, `UNITY_EMAIL` and `UNITY_PASSWORD` may also be required. The current workflow stops with an explicit error when the license secret is missing. No APK is considered available until the workflow succeeds and the APK artifact is present.

Android signing is not configured in this first scaffold. A persistent Android keystore must be integrated before publishing installable update releases.
