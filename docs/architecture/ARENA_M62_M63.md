# Level1 · M6.2 baseline and M6.3 population

Unity 6000.3.30f1, macOS arm64, starting revision `cca1c782`. These are the first two steps of the Arena plan following the M6.1 Jack showcase. Ordinary entries still use the three fixed anchors and the original weighted cooldown scheduler. Level1 geometry, camera, shared NavMesh, first-person scene and score persistence are unchanged.

## M6.2 measurements

[Machine-readable trials](arena-trials.json) include the scene metrics and every sampled arrival as [active seconds, type, 3D player distance, x, y, z]. The first three trials were made before changing the manager. The other three use the new ledger. [ArenaProbe](../../Assets/Scripts/ArenaProbe.cs) runs only when compiled with ARENA_PROBE. It uses a dedicated app identity, loads Level1 directly and keeps a stationary player alive with 100,000 HP. The player never shoots. Each sample covers 65 seconds at a forced 1/60 s simulation delta. First damage and new arrivals are measured from the first post-start frame. Wall times are headless frame intervals excluding the initial mesh audit. They cannot predict rendered frame rate.

**Reachable area.** Across all six samples, 1,092 of 1,112 walkable triangles passed the player-to-centroid path test. Total horizontal area was 1,884.63. Connected area was **1,853.76 square units**. The probe sums half the absolute Y component of each triangle cross product with agent type 0, Walkable mask 1, complete path and endpoint within 0.05 units. This assumes one main surface and a single loaded bake. Small islands, ambiguous projections and larger enemy clearance still warrant separate checks.

A later 2× layout should target 3,707.52 connected units. The proposed ±5% band is 3,522.14 to 3,892.89 with a maximum layout gap of 185.38. No expansion was applied here.

| Original anchor | World X, Z | Path length from player | Corners |
|---|---|---:|---:|
| ZombieSpawnPoint | 21.29, 14.19 | 25.58 | 4 |
| ZombieSpawnPoint (1) | −19.72, 7.14 | 21.85 | 10 |
| ZombieSpawnPoint (2) | −6.41, −5.64 | 8.55 | 2 |

**The opening encounter matters.** Level1 already contains an active Clown and Titan Zombunny. Their Awake events occurred before the old manager subscribed. The original counter missed both. They remain present and now count toward global and type caps. First damage occurred before the first scheduled group in every sample. The Clown's 15 s and Titan's 180 s start buffers apply only to scheduled reinforcements.

| Path | Seed | Arrivals | Peak HUD | Min distance | Median | Max | First damage (s) | Frame median (ms) | p95 (ms) |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| baseline | 623 | 28 | 27 | 8.6 | 20.83 | 28.86 | 1.307 | 0.826 | 1.258 |
| baseline | 624 | 31 | 29 | 6.72 | 22.17 | 26.97 | 1.307 | 0.832 | 1.254 |
| baseline | 625 | 30 | 29 | 8.45 | 21.94 | 36.08 | 1.307 | 0.788 | 1.125 |
| ledger | 623 | 28 | 28 | 7.91 | 21.02 | 30.29 | 1.307 | 0.82 | 1.436 |
| ledger | 624 | 32 | 33 | 8.4 | 19.27 | 27.26 | 1.307 | 0.899 | 1.348 |
| ledger | 625 | 35 | 35 | 6.65 | 15.13 | 31.53 | 1.307 | 0.826 | 1.432 |

Arrivals exclude the two scene actors and deduplicate repeated spawn events by instance ID. Peak is the sampled manager count. Baseline includes dying registered objects until destruction. The new counter samples live population including starting actors and releases deaths on the next decision. These columns have different meanings.

| Scheduled type | Original total | Ledger total |
|---|---:|---:|
| Zombunny | 25 | 31 |
| ZomBear | 28 | 32 |
| Hellephant | 11 | 11 |
| ZomDuckk | 9 | 7 |
| Clown | 9 | 8 |
| Giant Zombunny | 3 | 3 |
| Giant Zombear | 3 | 2 |
| Giant Hellephant | 1 | 1 |
| Titan Zombunny | 0 | 0 |

The samples gave 89 and 95 new arrivals. The same seeds do not imply an identical encounter sequence. The new offspring stream no longer consumes Unity's shared random draws and publication occurs in LateUpdate. A separate legacy rollback run at seed 623 confirmed registration on the old path. It recorded 27 arrivals versus 28 in the original sample, so this probe does not establish deterministic simulation. The three new p95 values were higher. Measure rendered play and use a fixed encounter trace before attributing performance or difficulty changes to the ledger. These samples are too short to assess late-run saturation.

**Known persistence issue.** The [migration report](UNITY_6_MIGRATION.md#L44) records failed local high-score persistence on both Unity versions. Death publishes PlayerDeath, while the save and snapshot listeners wait for GameOver. The probe never enters results or posts scores. Fixing records remains separate work.

## M6.3 ownership

- [EnemyManager](../../Assets/Scripts/Managers/EnemyManager.cs) owns the existing timing, points and weighted rows. A new roster is bound on Level1 load. Scene actors match exact prefab names once at startup. Renaming one requires updating the matching definition. The manager coalesces scheduled calls, processes child work first and sends one count when the live total changes.
- [PopulationLedger](../../Assets/Scripts/PopulationLedger.cs) owns per-run IDs, live entries, reservations and waiting requests. Only live and reserved entries consume slots and threat. Reserve checks the global and type caps for each member. Activation transfers a reservation exactly once. Pending deaths block ordinary admission. Ordered death processing and child requests happen in the same decision, so a last-enemy split cannot briefly signal clear. A request belongs to one roster instance, parent ID and flattened child ordinal across both sites.
- [ArenaRoster](../../Assets/Scripts/ArenaRoster.cs) binds actors before activation and snapshots both Clown sites at death. Completed callbacks against a finished roster cannot affect the next one. [EnemyHealth](../../Assets/Scripts/Enemy/EnemyHealth.cs) leaves score at the animation event with a once-only guard. Destruction without death releases the actor without inventing a reward or offspring.
- [SpawnClown](../../Assets/Scripts/SpawnClown.cs) contributes one or two children per site, with the original 16% bonus chance and a separate random stream. The parent therefore requests 2–4 children with mean 2.32. Ordinary groups cannot spend reserved slots. The pressure target defaults to unbounded until the progression stage. Tests exercise overflow and a falling target explicitly.
- The provisional costs are 4 for a Clown, 2 for a MiniClown and 1 for other types. Global cap 100, MiniClown cap 20, existing limits for other types. Child requests become due after one active second from death processing and expire five active seconds later. At most eight requests are tried per decision, with up to 17 local candidates each. Pause freezes the clock. Run termination cancels waiting and reserved requests and logs the reason.
- Child placement starts at the site, searches out to six units, checks a complete path, four units of separation from the player's projected position, physical support, body clearance and sibling spacing. A 0.75 s melee grace period follows activation. Ordinary groups retain legacy placement risks until M6.4. The general spatial sampler, camera policy, enlarged layouts, four modes, testing UI, experimental records and Jack combat are deferred.

## Validation and reproduction

[PopulationChecks](../../Assets/Editor/PopulationChecks.cs) runs 22 assertions, including a seeded 10,000-step randomized accounting check. Cases cover the pair at 98, full-cap siblings, simultaneous deaths, duplicate callbacks, paused time, transfer, partial and blocked splits, deadlines, overflow, falling targets, final-enemy clearance and termination.

| Split seed | Children activated | Animation rewards including the two parents | Cancelled on replay |
|---|---:|---:|---:|
| 623 | 2 | 4 | 2 |
| 1 | 3 | 5 | 3 |
| 18 | 4 | 6 | 4 |

The split test cancels ordinary scheduling, kills the two authored enemies, repeats a lethal hit, pauses for 90 frames, checks navigation and attack grace, kills the children and waits for animation events. It reloads Level1, triggers a new split, sends PlayerDeath before activation and checks cancellation. These checks found two defects during implementation. Floorboard colliders extend above the baked surface, so body clearance now uses a downward support ray. A duplicate score manager can fire GameStarted between player destruction and scene binding, so that reset waits for the next scene load.

The final project validation passed 33 scenes and prefabs with 57 existing legacy lighting warnings. The separate seven-scene macOS development build succeeded with 0 errors and 22 warnings. In the Editor, use **Tools → Zombtoy → Check Arena population** for the pure accounting tests. From a closed macOS checkout with the Unity CLI on PATH, run the following to build the isolated probe and generate fresh reports under Builds/Arena.

```sh
bash DevTools/shell_scripts/validate-arena.sh
```

The script uses the `-legacyArena` launch switch to select the previous Level1 scheduler and direct splits for comparison. Omit it for the new path. The standard macOS build contains no probe hooks. For manual review, choose isometric play, kill the opening Clown, pause during its death animation, resume and verify the children, then replay. Check visual spacing and reaction time under movement. Those judgments remain open.
