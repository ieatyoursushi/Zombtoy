# M6.6 · Arena progression

[Design plan](page://page_fa806943e7c88191ab2ce514bdff027c) · [Mathematical specification, §2–3](page://page_7dd2a43d35a48191a579e057302ea9a1) · [Population](ARENA_M62_M63.md) · [Placement](ARENA_M64.md) · [Rooms](ARENA_M65.md)

For current run isolation and server startup see [M6.7 Game Testing](ARENA_M67.md). The score behavior below describes the original M6.6 build.

## Play and observe

Level1 starts in **Hybrid, Mostly Open, Instant** with zero enemies, reservations and threat. The scene's Titan Zombunny, Clown and stray EnemyRocket Variant are inactive. All scheduled types remain available. The first ordinary group can enter at three active seconds.

In Unity, choose **Tools → Zombtoy → Next progression** and optionally **Next Level1** before entering Isometric. Selections last for the Editor session. A new run resets the clock, random streams, cooldowns, wave state and feedback. In a macOS build, quit between launches.

```bash
./zt build
./zt play                    # Hybrid
./zt play continuous
./zt play waves cover
./zt play adaptive
```

The player accepts `-progression hybrid|continuous|waves|adaptive` or 1–4 respectively. Layout flags remain independent. The wave banner shows remaining **reinforcement cost**, then clearing or intermission. **F6** adds mode, phase, target, committed threat, excess and smoothed Adaptive signal to the spatial overlay. `-fixedArena` and `-legacyArena` retain their comparison schedulers. Level3 keeps its existing clock.

**Score boundary.** The command-line and Editor switches are development conveniences. Manual play uses the existing score and leaderboard behavior. The automated probe has its own app identity and stays in Level1. Game Testing, experimental records and Glow belong to M6.7.

## From target to a real admission

1. `EnemyManager` constructs one `EncounterDirector` per spatial run and cancels the repeating spawn callback. `LateUpdate` calls `ArenaRoster.Tick` only when play is active. After ≥0.1 scaled seconds, the roster takes one step using the actual elapsed interval. A slow frame cannot accumulate catch-up groups.
2. `PopulationLedger.Step` resolves queued deaths, expired requests and offspring first. Committed threat C sums costs of live and reserved enemies. Waiting children have priority. The policy in `Progression.cs` observes active time, clear state, health, recent damage and confirmed deaths. It returns a target B, admission limit q and phase.
3. The director samples one eligible row by the existing weights. A row requires an elapsed buffer and cooldown, free capacity under both caps, and cost **w ≤ max(0, B − C)**. Waves also require w ≤ remaining allocation. A group is limited to three entries. The ledger checks each reservation and the M6.4 sampler checks each position. Their RNG streams remain independent of selection.
4. Only successful entries consume allocation. The next group interval starts at 3 s and multiplies by 0.99 after each successful group down to 0.6 s. An empty pool waits. A failed placement retries after at least one second. If B falls below C, ordinary admissions stop. Survivors stay, and children retain M6.3 overflow and expiry rules.

The cost column in Level1 is independent of selection weight. These are provisional pacing values for playtesting.

| Threat | Type |
|---:|---|
| 1 | Zombunny, ZomBear |
| 2 | Hellephant, ZomDuckk, MiniClown (offspring) |
| 4 | Giant Zombunny, Giant Zombear, Clown |
| 6 | Giant Hellephant |
| 10 | Titan Zombunny |

## Four policies

All times below are active seconds. Integer targets round down, so rounding cannot authorize excess cost.

- **Continuous** uses b(t) = min(60, 6 + 9t/60). The first trial uses a linear rise of nine points per minute, reaching the ceiling at six minutes.
- **Hybrid** uses clamp(b(t) × (1 + 0.30 sin(2πt/50)), 3, 60). The lower half-cycle reduces reinforcement pressure. Surviving enemies can keep attacking. Amplitude zero recovers Continuous exactly.
- **Numbered Waves** starts n at 1 with allocation Wₙ = min(120, 8 + 4(n − 1)) and simultaneous target Bₙ = min(60, 5 + 2(n − 1)). Ordinary admissions debit Wₙ once. Kills give no refund. Children never debit Wₙ. A remainder closes only if no configured positive-weight cost fits both budget and target. Eight consecutive failed placements enter Blocked for five seconds before retrying. After exhaustion, live, waiting, reserved and queued deaths must all clear before a five-second intermission. Intermission sets B = q = 0.
- **Adaptive** uses clamp(b(t) + u, 3, 60). Each update blends damage fraction per second d and confirmed deaths per second k with α = 1 − exp(−Δt/5). Deaths follow the roster's existing enemy death semantics, including detonations. Starting at 3 s, compute s = clamp((health fraction + min(1, k) − min(1, d/0.1))/2, 0, 1). Smooth s with the same α from 0.5. For e = smoothed − 0.5 the desired correction is 6 sign(e) max(0, |e| − 0.05)/0.45. Move u toward this value by at most Δt, bounding the correction to ±6 points and its speed to one point/s. The slew bound applies to u before integer rounding.

## Validation

Unity 6000.3.30f1, macOS Apple M3 Max. Use a closed checkout for fresh builds. `./zt checks` runs 22 population assertions, 250,000 sampler draws and 12,626 progression checks. `./zt arena policies` builds the isolated player and runs all four modes in both expanded rooms. `./zt arena full` adds the M6.3–M6.5 suites. Append `--reuse` only when the last probe still matches the source. Reports, traces and logs are under `Builds/Arena`.

The 105-second Mostly Open trial uses seed 623, a stationary high-HP player, a pause before admission, scripted clears every four seconds from 18 through 94 s, and a 75%-of-max injury at 60 s. Each trial checks caps, activation cost, buffers, NavMesh membership, safe distance, path, grace, replay and mode-specific invariants. The first enemy arrived at 3.0 s and the first hit at 11.8 s in all four runs.

![Target and actual committed threat, sampled once per second](ARENA_M66.svg)

| Mode | Arrivals including children | Children | Peak live | Peak threat | Longest interval between enemy hits |
|---|---:|---:|---:|---:|---:|
| Hybrid | 60 | 9 | 6 | 14 | 40.4 s |
| Continuous | 65 | 9 | 7 | 14 | 34.4 s |
| Numbered Waves | 42 | 6 | 5 | 11 | 28.1 s |
| Adaptive | 65 | 9 | 7 | 14 | 34.4 s |

Wave 5 began within the trial. The replay disabled all weights, restored them with a physical blocker over the room, then removed the blocker. The allocation stayed at 8 while blocked and spending resumed safely. The synthetic ledger also exercised delayed final splits, nonrefundable costs, an unspendable remainder and repeated overflow.

The Adaptive correction ranged from −1.98 to +4.17 in the sampled trace. Rapid clears left enough capacity for Adaptive and Continuous to admit the same number. A separate 50-second replay excluded contact detonators to prevent self-kills, kept all other enemies alive and applied the same injury at 18 s. At 50 s, Continuous had admitted 12 enemies for 13 points and Adaptive seven for eight points. Hybrid reached ten for 12 points and spent 20.1 s over target before recovering. No actor was removed to reduce pressure.

Distributed Cover passed all four trials with first hits at 11.5 s. The crowded replay again admitted 8 points under Adaptive and 13 under Continuous. In the scripted clear trial the longest intervals between hits were 76.2–84.0 s in Cover versus 28.1–40.4 s in Open. Check how often cover interrupts pursuit during normal play before tuning the baseline. All eight trials had zero expired requests and zero placement deferrals outside the deliberate blocker test.

The full suite retained connected areas of 1,853.76, 3,704.47 and 3,704.51. Both expanded rooms passed 24 pickup checks, eight pursuits and 16 route legs each. Nine split and replay trials covered two to four children. Only split and traversal fixtures reactivate the old actors. Across three seeds per expanded layout the 65-second headless Hybrid trials recorded p95 frame times of 0.79–0.85 ms. These exclude rendering. Asset validation passed 33 scenes/prefabs with 57 existing legacy lighting warnings. The seven-scene development player built and passed local signature verification.

`./zt lint` reports 5,718 pre-existing whitespace diagnostics across the generated Unity projects and backend. A comparison of reported paths and line ranges against the M6.6 diff found none on added or modified C# lines. Unity also reported project loading warnings through the .NET formatter. The Unity builds and probe checks above are the compile and runtime evidence.

The scripted injury and clearing schedule isolate control behavior. Hit intervals depend on those interventions. Human playtesting is still needed to tune difficulty, recovery and the usefulness of Adaptive feedback.
