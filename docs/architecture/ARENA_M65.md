# M6.5 · Mathematical arena expansion

[Compare the three rooms, reachable floors and recorded spawns](ARENA_M65.html) · [Baseline](ARENA_M62_M63.md) · [Spatial selection](ARENA_M64.md)

Unity 6000.3.30f1 on Apple M3 Max. Branch `codex/m65-arena-expansion` starts at `48a5f2d6`. Scope follows [the arena plan](page://page_fa806943e7c88191ab2ce514bdff027c) and [mathematical specification](page://page_7dd2a43d35a48191a579e057302ea9a1).

## Play and compare

- **Editor** — Tools → Zombtoy → Next Level1 → Mostly Open, Distributed Cover or Original. Start from `Assets/Menu.unity`, press Play and choose Isometric. Selection lasts for the Editor session and takes effect on the next Level1 load. Edit mode shows the original room.
- **Local macOS review** — In `Builds/M65`, open the desired layout's `.command` launcher. Quit the running player before switching. `Zombtoy.app` alone selects Mostly Open. For command-line launches the alternate switches are `-coverArena` and `-originalArena`. These select geometry independently of `-fixedArena` and `-legacyArena`. Use Original for historical comparisons.
- **F6** toggles the same spatial overlay. The overlay follows the loaded triangle bounds. Try V and wheel zoom, circle behind the stool and dollhouse, then run the center lanes and switch sides around the truck. The normal review player has the existing score and backend behavior. Only the probe has a separate application identity.

| Original | Mostly Open · default | Distributed Cover |
|---|---|---|
| ![Original bedroom](m65/Original.jpg) | ![Open bedroom](m65/MostlyOpen.jpg) | ![Cover bedroom](m65/DistributedCover.jpg) |

All three overhead renders span 104 world units with +Z up. A temporary overhead light makes the furniture visible for inspection. The live game keeps the skybox refresh, directional lighting, dark planks and neon toys. Blue star lamps mark the west, pink lamps the east.

## Geometry and invariants

Let $T=2A_0=3707.52$ with $A_0=1853.76$. The acceptance tests are $|A_ℓ-T|≤185.376$ and $|A_{open}-A_{cover}|≤185.376$. Each area must be in [3522.144, 3892.896].

| Room | Walkable before path filter | Connected triangles | Connected area | Deviation from T |
|---|---:|---:|---:|---:|
| Original | 1884.63 | 1092 / 1112 | 1853.758 | reference |
| Mostly Open | 3733.25 | 1009 / 1034 | 3704.474 | −0.0822% |
| Distributed Cover | 3733.37 | 1014 / 1039 | 3704.506 | −0.0813% |

The gap is about **0.032 square units**, or 0.00086% of T. Connected areas use the double accumulator in [ArenaSurface](../../Assets/Scripts/ArenaSurface.cs). The independent probe sums in float and differs by under 0.002 units.

1. Start at $s=√2$. Gross area scales as $s^2$, but the reachable fraction $f$ changes, so $A_1/A_0=s^2 f_1/f_0$. The first hybrid bakes reached 4138.64 and 4134.85. The toys occupied a smaller fraction of the room. At 1.346 with revised placements both measured about 3696 before the lamps. Refit the common scale after placing the lights and checking clearance.
2. [ArenaLayout.Arrange](../../Assets/Scripts/ArenaLayout.cs) scales only the room shell in XZ. Four overlapping rails have inner faces at perpendicular distance $24.5s$ from the center along the 45° diagonals. At $s=1.3575$ the inner square is **66.5175 × 66.5175**, gross area 4424.58. In plan, $|x|+|z|≤√2·24.5s$. Thus $F-A_ℓ$ is about 720.1 in both rooms, including obstacles, border clearance and excluded fragments. Physical floor support comes from Planks. A separate 200-unit Floor-layer plane covers mouse aim at the corners.
3. In $s^β$, familiar vehicles use $β=0$. Furniture uses partial, uniform object scaling of 1.08–1.18 with the child colliders attached. Prop positions are authored world coordinates. Both rooms reuse five additional toy groups and eight original [Blender nightlights](../../DevTools/starlost.py). The imported lamp is 1.82 × 0.45 × 1.73 units, unit scale, bottom pivot, no rig, three Built-in Standard materials and one box collider. Both layouts retain the player, opening actors and their proportions. Health and ammo use the existing managers, pickup heights and timers. Their 10 and 14 anchors are distributed across the new floor.
4. [ArenaBake](../../DevTools/ArenaBake.cs) collects the environment's layer 9 physics colliders after running the same arrangement. Only Planks is Walkable. The old Level1 scene's saved settings take precedence over current project defaults. Type 0 uses radius 0.75, height 1, climb 0.4, slope 47.3° and voxel width 0.025. Keep one loaded ground layer. For each Walkable triangle, sum $|((b-a)×(c-a))_y|/2$ only when a complete player-to-centroid path ends within 0.05 units. The bake already includes clearance. Exclude disconnected pieces once. Physical checks test the result separately.
5. Level1's Environment owns the three references. The original shared NavMesh asset and Level3 remain unchanged. The Level1 scene no longer auto-registers the legacy bake. Early Awake installs only the selected data, enables the two authored agents, then the existing scene-loaded callback builds the roster and sampler. Native agents otherwise register too early. On destroy the layout removes its own handle. Static batching is disabled on the moveable environment. The old manager box is disabled for the expanded run and restored on exit if it survives. The camera cuts away four tall props when the live ray from the player’s head toward the camera intersects their local bounds. This changes visibility only.

## How the routes differ

The open room moves the robot, firetruck, hearse and train toward the edges. Distributed Cover moves them to (−9, 9), (9, 8), (−8, −9) and (9, −8) in XZ. This keeps two perpendicular escape lanes and lets players choose the inner or outer path around each group.

| Observation | Original | Mostly Open | Distributed Cover |
|---|---:|---:|---:|
| Blocked directions at 20 units | 132 / 360 | 0 / 360 | 104 / 360 |
| Path to anchor 0 | 25.58 | 25.85 | 25.88 |
| Path to anchor 1 | 21.85 | 21.15 | 21.52 |
| Path to anchor 2 | 8.55 | 8.55 | 8.55 |
| SW, NW, SE, NE diagonal lengths | first two unavailable | 21.93 each | 22.06, 22.26, 23.37, 23.32 |
| Diagonal path corners including ends | — | 2 each | 3, 4, 5, 6 |

The direction test sweeps a 0.05-radius sphere at height 1.1 from the center every degree against static scenery. It measures geometric screening. Explosions and enemy-specific attacks retain their own damage rules. Diagonals connect (±16, 0) to (0, ±15). The player also traversed both orthogonal alternatives in each quadrant. Original lacks the same free western paths. Anchor routes are diagnostic distances to the old fixed spawns. The default sampler still draws from connected area.

## Regression evidence

- The asset validator passed 33 scenes and prefabs with the same 57 legacy lighting warnings. Pipeline reported zero Console errors after the second bake. The seven-scene universal macOS release built, passed local ad hoc signature verification and started headless at Menu. Menu's existing Result component logged its missing ScoreManager fallback. No changes to local score persistence, input, rendering pipeline, first-person gameplay, spawn policy, population or difficulty.
- [LayoutTrial](../../Assets/Scripts/LayoutTrial.cs) checked every connected centroid for physical support, 33 rays per rail, 24 pickup paths with body clearance and aim-plane coverage, live health and ammo, both opening agents and camera follow. In each expanded room a scripted Rigidbody completed four rectangular circuits (16 legs). The Giant Hellephant (body radius 2.8) and Titan Zombunny (2.25) each pursued from four points 36 units out to within four units. Eight pursuits and their independent lane sweeps passed per room.
- Population checks passed 22 assertions, including the randomized ledger test. The area sampler passed 250,000 draws. Split seeds 623, 18 and 1 produced two, four and three children respectively in every room. Pause, attack grace, replay and pending cancellation passed.
- Each [SpatialTrial](../../Assets/Scripts/SpatialTrial.cs) covered nine ordinary archetypes, 36 camera-independence pairs, eight extremal player positions, a blocked map and cache refresh. Seed 623 recorded 30 admissions, 30 finalist queries and zero deferrals per room. The smallest horizontal margin over the required separation was 8.81 in Open and 8.64 in Cover. All traced actors had active grace and navigation. Both new rooms were also checked in rendered probe windows with `-spawnMap`.

### Headless timing

Stationary high-health player, no firing, 65 active seconds at simulated 1/60 s. Each cell gives median / p95 wall interval in milliseconds across 3901 frames. Initial geometry audit excluded. Runs are separate from the trace with extra instrumentation. Each seed yielded the same arrival count across rooms.

| Seed | Arrivals | Original | Mostly Open | Distributed Cover |
|---|---:|---:|---:|---:|
| 623 | 30 | 0.886 / 1.299 | 0.708 / 1.102 | 0.718 / 1.059 |
| 624 | 38 | 0.819 / 1.389 | 0.774 / 1.111 | 0.748 / 1.133 |
| 625 | 32 | 0.823 / 1.245 | 0.793 / 1.276 | 0.756 / 1.206 |

The authored pair still attacks before the scheduler. First damage was 1.307 seconds in Original and 1.287 in both expansions. These three seeds do not establish a speedup, rendered FPS, difficulty equivalence or late-run balance. Large-body clearance is verified on the intended lanes only. The shared reference bake cannot certify every giant turn or crowd interaction. Physical controls, occlusion during rapid movement, audio and long play sessions still need owner review.

## Reproduce

With a single saved, clean scene open in the isolated Editor, rebake after geometry changes only. From the worktree root run the following command. It updates the two dedicated assets and writes survey PNGs under `Builds/Arena`.

```sh
unity command --project-path "$PWD" script run --file DevTools/ArenaBake.cs --entry ArenaBake.Run
```

Close that Editor before running the project and player regressions. Reports go to `Builds/Arena` for Original and its `open` and `cover` subdirectories. The separate probe app loads Level1 directly. Run the survey export after all three traces succeed. Convert the three matching plan PNGs to JPEG in `docs/architecture/m65` with the same filenames and refresh the measured text if geometry changes.

```sh
bash DevTools/shell_scripts/validate-unity.sh assets
bash DevTools/shell_scripts/validate-arena.sh
python3 DevTools/arena-survey.py
```

The local player uses the [migration build procedure](UNITY_6_MIGRATION.md#local-review-files). The Blender source can be rerun with `blender --background --factory-startup --python-exit-code 1 --python DevTools/starlost.py`. It writes a trial FBX outside Assets. Preserve the imported GUID and material order if replacing the mesh.

Installed package references consulted include Pipeline’s `connectivity.md`, `scripts.md`, `editor-lifecycle-and-observability.md`, `build-and-compilation.md` and `capture.md`, plus AI Navigation’s `CreateNavMesh.md`, `NavInnerWorkings.md`, `NavMeshSurface.md`, `AboutAgents.md`, `NavMeshAgent.md` and `MixingComponents.md`.
