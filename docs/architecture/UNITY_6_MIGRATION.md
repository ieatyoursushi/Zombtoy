# M5.5 · Unity 6 migration

## Editor decision · 14 December 2026

Pin **Unity 6.3 LTS (6000.3.30f1)** for this branch. The installed Unity CLI 1.0.1 listed it as the newest 6.3 patch on this Mac. [Unity's support policy](https://unity.com/releases/unity-6/support) covers 6.3 through December 2027. The [6.3 patch](https://unity.com/releases/editor/whats-new/6000.3.30f1) has a year of patch history behind it. That gives this project a smaller compatibility change to verify across legacy UGUI, navigation, Built-in rendering and Mono.

[6.7 LTS](https://unity.com/blog/unity-6.7-lts-is-now-available) launched on 9 December with two years of support, about one year more. Its first [6000.7.0f1 release](https://unity.com/releases/editor/whats-new/6000.7.0f1) lists a Metal Editor memory leak when maximizing and restoring windows on macOS. Reassess a patched 6.7 before 6.3 support ends. No 6.7 compatibility test was run. The [Unity Pipeline package](https://docs.unity.com/en-us/unity-cli/unity-pipeline/unity-pipeline-package) requires Unity 6.0 or later, so either version leaves room for M6 automation. This migration adds no agent integration.

## Isolation and rollback

The starting point is PR #34, `f0f70a64`. A clean Git archive of that commit supplied the 2022 baseline. The migration lives on `codex/m55-unity6` in its own worktree with an independent Library. The original checkout and Editor stay on 2022.3.37f1. The three deferred stashes remain parked.

To roll back, close the migrated Editor and run the original checkout with 2022.3.37f1. For a separate reference later, create a fresh detached worktree at `f0f70a64` and open it with 2022.3.37f1. Never downgrade the upgraded directory or share its Library. PlayerPrefs and the local leaderboard are outside Git. Use the M5 backup procedure for Editor testing and an isolated database for test writes.

## Migration record

1. Keep the original checkout open only with its own Editor. Use `unity install 6000.3.30f1 -a arm64` to install the Editor and the optional `windows-mono` module. macOS Mono support ships with the Editor. Confirm the version and owner-approved terms with `unity terms status 6000.3.30f1`.
2. For the first upgrade only, run the selected executable in the linked checkout with `-batchmode -accept-apiupdate -projectPath "$PWD" -executeMethod ZombtoyValidation.ValidateProject -logFile /private/tmp/zombtoy-upgrade.log`. Inspect the generated changes before the next import. For normal use, follow [Unity validation](UNITY_VALIDATION.md).
3. Keep uGUI 2.0.0 with its integrated TextMesh Pro, built-in Test Framework 1.6.0 and AI Navigation 2.0.17. Remove the redundant standalone TMP dependency. The original baked NavMesh remains shared by Level1 and Level3. Revert automatic changes to Ads, Analytics, Collab, IDE packages, IAP, Timeline and XR helpers. Omit the proposed Multiplayer Center and extra optional modules. A second cold import resolved the same lockfile, including Unity-selected transitive Services, Newtonsoft, NUnit and module versions. Preserve Unity's default package policy and disabled multiplayer settings.
4. Keep the 33 texture importer metadata updates reproduced independently from the original assets. Preserve GUIDs. No textures, levels, prefabs, animations, input bindings or materials were edited. Menu builds generate unreferenced lighting and reflection files in five scene-named folders under Assets. Check file ownership before setting these aside. No existing assets were removed.
5. Replace six deprecated searches with first-match or InstanceID-sorted equivalents. Both shell launchers now target the checkout containing the script, even from another directory. M5 validates exact scene indices, Built-in rendering and legacy input.
6. Restore skybox ambient lighting. Unity's [environment lighting upgrade notes](https://docs.unity.com/en-us/engine/6000.3/manual/upgrade-guides/upgrade-guide-unity6) describe the change in automatic baking. Both levels use custom skyboxes without a baked lighting asset. `LegacySkyLighting` refreshes the active environment once when either gameplay scene loads. No lighting rebalance or render pipeline conversion.

## Verified results

| Check | 2022.3.37f1 | 6000.3.30f1 |
|---|---|---|
| M5 import and inspection | 7 scenes, 26 prefabs, 0 errors | Identical set, 0 errors |
| Unresolved lightmap parameters | 57 | Same 57 |
| macOS development BuildReport | Succeeded, 0 errors, 12 warnings | Succeeded, 0 errors, 13 warnings |
| Instrumented macOS player | 46 checks passed | 46 checks passed |
| Results, temporary SQLite and leaderboard | 1 kill, 14 points, rows 123 and 14 | 2 kills, 39 points, rows 123 and 39 |
| Local HighScore and LastRunScore after relaunch | Absent | Absent |
| Review builds | Baseline development player only | Universal macOS release launched, Windows x64 release built |

The main menu, settings, return and perspective-selection images matched pixel for pixel at 960 × 600. Before the lighting fix, the normalized first-person mean absolute difference was 0.0331. After the fix one pixel differed by one 8-bit step. Moving characters, projectiles, particles, random spawns and frame timing vary. Compare those by behavior. The different run scores are observations, not deterministic expectations.

The scripted runs used disposable standalone copies, each with its own app identifier, an isolated .NET 8 content root and a fresh SQLite database on localhost port 3000. The test harness invoked serialized UI callbacks and supplied scripted input through a test-only alias. The stationary player received extra health to survive until item spawning. Tests moved spawned pickups into contact and applied controlled damage. They observed healing, ammo increases, enemy navigation, hit particles, a kill event from the death animation, results and a backend POST followed by leaderboard retrieval. The runs also checked movement and stamina in both levels, camera and flashlight toggles, the in-range Titan marker, firing and reload, four slots, pause/resume, death, replay, exit, score reset and all seven scenes. Active audio sources and animators were sampled. No runtime exceptions or visible error shaders were recorded in these runs.

The review players contain no input shim or probe. The macOS release launched to Menu, including after signature verification. Computer-use clicks did not advance PLAY, as in M5. Physical input, sound quality, effects timing, long sessions and overall feel need human review. Windows was cross-built only. WebGL, mobile and the legacy Dreamlo service were not tested.

## Remaining issues

- The .NET score survives in SQLite. Local high-score persistence did not work in either tested death flow. The player fires `PlayerDeath`, while the save and snapshot handlers subscribe to `GameOver`. No active call to `GameEvents.GameOver()` was found. The results screen can still use live data. Investigate separately before changing score semantics.
- Baseline warnings include the unused AllSky Unity 4 demo camera component, EnemyManager fallback lookups, unused fields and the legacy WWW client. Unity 6 flags the existing VS Code package and IAP 4 as deprecated. The unlinked Unity cloud project cannot upload native symbols. The local builds succeeded without cloud credentials.
- The CLI Windows build waited on its authentication broker. Direct Editor batch mode succeeded. No account changes or new integrations were needed.

## Local review files

On the migration Mac, open `Builds/M55/macOS/Zombtoy.app`. Keep the entire `Builds/M55/Windows` folder with its executable. `Builds/M55/Reference` contains the two reports, screenshots, logs, comparison and disposable probe sources with local reproduction instructions. These are local, Git-ignored artifacts. Neither player was published.

To reproduce the macOS review build, use a fresh output directory from this worktree. The existing IAP bundle's signature referenced omitted Unity metadata. Re-sign only the generated plug-in and app for local review. This is ad hoc signing without notarization.

```sh
editor=/Applications/Unity/Hub/Editor/6000.3.30f1/Unity.app/Contents/MacOS/Unity
out="$(mktemp -d)"
app="$out/Zombtoy.app"
"$editor" -batchmode -quit -projectPath "$PWD" -buildTarget OSXUniversal \
  -buildOSXUniversalPlayer "$app" -logFile "$out/review.log" &&
  grep -q 'Build Finished, Result: Success' "$out/review.log" &&
  codesign --force --sign - "$app/Contents/PlugIns/unitypurchasing.bundle" &&
  codesign --force --sign - "$app" &&
  codesign --verify --deep --strict "$app"
```

For Windows on a separate clean copy, use `-buildTarget Win64 -buildWindows64Player "$out/Zombtoy.exe"` in place of the macOS target and output flags. Skip the macOS signing steps.

## Owner playtest

1. Start the local .NET backend if testing score submission. Launch the review app, visit settings, adjust music, return and press Play.
2. Choose Isometric. Check movement, mouse aim, sprint and recovery, V, wheel zoom, flashlight, all four slots, reload, pickups and effects. Compare lighting, audio timing and controls with 2022.
3. Watch the Titan target appear and clear as you move in and out of range. Let enemies pursue, deal damage and score kills. Pause, resume and die.
4. Check results and the leaderboard, then replay in First Person. Verify mouse lock, sensitivity, movement, firing, HUD, pause and exit. Check the score resets for a new run.
5. Relaunch and compare saved values with the baseline caveat above. Report any new differences with scene, steps and screenshot.
