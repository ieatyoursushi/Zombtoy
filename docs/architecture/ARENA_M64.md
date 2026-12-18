# M6.4 · Spatial placement on the original Level1 bake

[Explore the recorded run and Scale lab](ARENA_M64_REPLAY.html) · [M6.2–M6.3 reference](ARENA_M62_M63.md)

Start isometric play and press **F6** (Fn+F6 on some Mac keyboards). The map shows the most recent draw, including the player at decision time in white, skipped points in rose, the weighted pool in amber and the winner in mint. It stays still between decisions. A multi-member group shows its last member. Launch with `-spawnMap` to start with it visible. The overlay observes state without consuming randomness. In the replay, the first Hellephant drew 48 points. The view removed 27, proximity removed one, and the physical checks removed two. One additional point was held for the inset fallback, leaving 17 for the first draw. The chosen point had a 6.7% chance and a 23.4-unit route.

The scene, pickups, two authored opening enemies, NavMesh data and physical obstacles remain intact. Timing, group size ranges and archetype weights still come from the existing scheduler. The Clown and Titan already in the room are exempt from the entry rules. They can deal damage before the first scheduled spawn. The original three anchors and their random group offsets remain available via `-fixedArena` for comparisons. `-legacyArena` keeps the pre-ledger rollback route.

## Why the sampling scales

[ArenaSurface](../../Assets/Scripts/ArenaSurface.cs) reads the loaded NavMesh at Level1 initialization. For the single ground layer and agent type 0, it filters Walkable triangles by a complete player-to-centroid path with endpoint tolerance 0.05 units. There are 1,092 connected triangles covering about 1,853.76 horizontal square units.

For vertices $a_i,b_i,c_i$ let $A_i=|((b_i-a_i)\times(c_i-a_i))_y|/2$ and $A=\sum_i A_i$. Draw triangle $i$ with probability $A_i/A$ by binary search on cumulative areas. For two independent uniform numbers $u,v$ in the unit square, replace $(u,v)$ with $(1-u,1-v)$ when $u+v>1$. The resulting uniform triangle point is

$$
p=a_i+u(b_i-a_i)+v(c_i-a_i).
$$

A patch $D$ inside that triangle therefore receives probability $(A_i/A)(|D|/A_i)=|D|/A$. A furniture edge divided into 50 triangles gains no extra weight from that subdivision. This uniformity describes **proposals**. Final arrivals are deliberately biased by safety and ranking.

Multiplying horizontal lengths by $s$ multiplies area by $s^2$. Relative triangle weights are unchanged under uniform scaling. A characteristic length $L=\sqrt A$ grows by $s$. Irregular geometry changes the weights, which the next bake supplies directly. No corners, fixed room radius or required number of enemy anchors enter the spatial path.

**Limits.** This assumes one loaded non-overlapping ground bake with the same agent profile. A stacked floor, multiple overlapping bakes or a different agent profile needs explicit filtering. The shared agent path establishes connectivity. Body clearance at the spawn cannot guarantee that a giant will fit every later turn. Large-toy traversal is a separate layout test. Moving or scaling renderers alone cannot update navigation. Load the matching bake before starting a run, or call `EnemyManager.RefreshArenaSurface()` after an in-scene replacement is ready. This rebuilds geometry, clears spatial history and preserves the roster, timers and random streams. Rebuilding issues one path query per walkable triangle and belongs at a layout boundary.

## Placement procedure

1. [EnemyManager](../../Assets/Scripts/Managers/EnemyManager.cs) chooses a ready prefab and requested group. Type, group and cooldown randomness are isolated from location draws and offspring counts. [ArenaRoster](../../Assets/Scripts/ArenaRoster.cs) checks ledger capacity before sampling each ordinary member.
2. [SpatialSpawner](../../Assets/Scripts/SpatialSpawner.cs) draws 48 candidates. The first member uses area sampling. Later members draw half in a uniform four-unit disk around the leader and half across the floor. MiniClowns try their recorded site and a local six-unit disk, preserving the death location on retry. Disk radius is $R\sqrt U$.
3. Project within 0.35 units. Check separation, static floor support, clearance for a conservative upright capsule derived from prefab scale and body dimensions, and separation from unpublished same-frame siblings. The Planks collider is above the bake, so the clearance test starts at physical support.
4. For ordinary arrivals, prefer bounds wholly outside the reference perspective at 16:9, 35° vertical FOV and 30° tilt, translated with the player. If necessary try the central 90% frame, inset 5% on each side. The live camera is free to zoom, lag or change projection. A visible ordinary arrival appears immediately. Children can appear locally in view.
5. With a separation floor $m$, prefer distance $\max(m,0.41L)$ using a linear falloff across $0.36L$. Score $f=0.7D+0.35C-0.75R+gG$. Here $D$ measures distance fit, $C$ tests extra clearance, $R$ measures the strongest nearby use among the last 32 entries with 12-second decay and radius $0.16L$, and $G$ favors staying within six units of the group or death center. Use $g=1.2$ for groups and $1.8$ for children. These are provisional tuning values.
6. For an eligible tier, draw with probability
$$
P(i)=\frac{\exp((f_i-\max_j f_j)/0.35)}{\sum_k\exp((f_k-\max_j f_j)/0.35)}.
$$
   Check the finalist for a complete path to the current player projection and recheck body clearance and separation before activation. The reusable path buffer rejects routes reaching its 128-corner limit. Remove a failed finalist, renormalize and retry up to six path checks total per member. A failed search defers the entry. A group can be partial. No unsafe fallback runs when the room is too small.
7. Separation is at least six horizontal units for ordinary entries and four for children, increased when the prefab's root reach estimate plus 0.6 units and nominal travel during grace is larger. This is a heuristic. The hard defense is a scaled-time attack gate of 1.0 s for ordinary arrivals and 0.75 s for offspring. Melee, both ranged launchers and Duck explosions check it. A Duck staying in contact can explode once grace ends. New arrivals can move and take damage during grace.

The Scale lab scales the horizontal floor about the recorded player while keeping the view and exclusion radius fixed. It estimates eligible area by triangle centroids for a ground point. It does not simulate physics, re-bake obstacles, recompute path width or predict encounters per minute. Entering 2× shows the geometric starting point for M6.5.

## Evidence

Use a closed macOS checkout with Unity CLI and run `bash DevTools/shell_scripts/validate-arena.sh`. The isolated probe has its own application identity. Reports and the full trace go under `Builds/Arena`. The embedded replay is a rounded snapshot of seed 623. For a rendered check, launch the resulting probe window with `-spawnMap`, `ARENA_SCREEN=1` and `ARENA_OUTPUT` set to the absolute PNG destination. The probe exits after capturing the first group. The controls and point selection were checked in headless Chrome.

- [SpatialChecks](../../Assets/Editor/SpatialChecks.cs) tested 250,000 draws over five length scales from 0.25× to 16×, including $\sqrt2$. Each scale used the same random stream. The one-quarter area triangle received 12,537 of 50,000 draws. The disconnected and zero-area triangles received none. All 22 prior population assertions passed.
- [SpatialTrial](../../Assets/Scripts/SpatialTrial.cs) exercised nine ordinary archetypes, 36 matched camera comparisons with changed position and orthographic zoom, four extremal player projections, a blocked map and an in-scene cache refresh. The blocked map deferred. The live trace recorded 30 successful decisions, no deferrals and 30 complete finalist queries. All 30 used the full reference frame. The smallest margin above the per-actor separation floor was 5.83 units. Probability sums were within 0.000000023 of one. All activated actors checked by the trace were on the mesh and had an active attack gate at spawn.
- Separate Clown trials exercised two, three and four children, pause, replay, kill counts and pending cancellation.

### Same-seed comparison

Each pair used a stationary, high-health player and 65 active seconds. The ordered types matched for seeds 624 and 625. For 623, the first 11 arrivals matched. Around 31.4 seconds the spatial run admitted a pair of Bears before a Duck died. The fixed run logged the Duck kill and skipped that opportunity. This is consistent with the ledger withholding admission while a death awaits processing. The logs do not record the precise rejection reason. Seeds control random streams, but the simulated encounters can diverge as travel time and deaths change. The fixed mode uses Unity's shared random stream for anchor choice and group offsets, so locations can also vary between repeats. These are observations from one batch, not estimates of a causal effect. Distances below are player-to-actor 3D distances at spawn. Locations are rounded to tenths on X and Z. Frame times are headless wall intervals. They exclude initial map-cache construction and do not predict rendered FPS.

| Seed | Placement | Arrivals | Distinct positions | Min distance | Median | Max | Frame p95 (ms) |
|---:|---|---:|---:|---:|---:|---:|---:|
| 623 | Fixed | 28 | 8 | 8.39 | 20.65 | 31.87 | 1.117 |
| 623 | Spatial | 30 | 30 | 12.60 | 20.43 | 26.98 | 1.192 |
| 624 | Fixed | 38 | 17 | 5.97 | 26.08 | 28.19 | 1.288 |
| 624 | Spatial | 38 | 38 | 14.99 | 21.22 | 33.87 | 1.299 |
| 625 | Fixed | 32 | 11 | 7.32 | 22.32 | 28.20 | 1.262 |
| 625 | Spatial | 32 | 32 | 12.96 | 20.75 | 26.22 | 1.497 |

First damage remained at about 1.31 seconds in these trials because of the authored opening encounter. The measured minima are observations from this sample. The exclusion and grace rules are the actual guarantees. Moving-player fairness and the feel of the new arrival distribution remain playtest questions.
