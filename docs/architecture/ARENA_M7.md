# M7 · Arena equipment

Unity 6000.3.30f1 on macOS, Built-in renderer. Start in Menu in a [smoke session](UNITY_VALIDATION.md). Run each check in Play Mode from the project root with `unity command --project-path "$PWD" script eval --file DevTools/ShotgunChecks.cs --timeout 60`, substituting the relevant script. Each starts in Menu and pauses the last frame. Stop Play and end the smoke session afterward. Editor smoke sessions isolate Game Testing records from the ordinary history. These scripts invoke game code, button callbacks and physics. They do not certify physical input or audio.

## M7.2 · Shotgun

Game Testing, Hybrid, Mostly Open, seed 623. ShotgunChecks passed a four-target line (20, 10, 5, 0), full first-hit damage at 7.5 m, expiry before 9 m, cover, close Zombunny kill after switching and interrupted reloads. The separate pump and barrel are in the [original Blender source](../../ArtSource/Weapons/README.md). One blast consumes one shell for nine pellets at 19 m/s over 34 degrees. Six shells at 1.2 s intervals give 150 potential damage/s while loaded. A dry tube must cycle and insert a shell, giving a minimum of 1.7 s and about 106 potential damage/s from empty. These are ideal rates before misses. HUD numbers remain visible on every slot.

A Unity editor-only missing CanvasGroup in the Game Testing entry was fixed by using Unity object truthiness. The test disables enemy navigation before creating off-map targets.
