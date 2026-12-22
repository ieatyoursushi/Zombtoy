# Zombtoy phase one · Arena benchmark

Unity 6000.3.30f1 on macOS. The baseline is M6 through Game Testing plus Night Knit Jack. M6.8 and later milestones are on hold. Keep the first-person scene, renderer, input and standard scoring independent of these experiments.

**Play** with `./zt build` then `./zt play`. Isometric starts empty with Hybrid, Mostly Open and Instant. In Play → Game Testing select seed **623** in Hybrid to see Jack among the opening admissions with the stationary player. For the cover room try `./zt play hybrid cover glow` and select Isometric. Runs launched with explicit settings stay in the experiment log. The launcher starts or reuses local scoring. The Editor still uses `./zt open` and a separate optional `./zt server`.

## What the benchmark establishes

| Question | Evidence | Limit |
|---|---|---|
| Can the room double in size and keep two distinct routes through the same footprint? | [Room comparison](ARENA_M65.md) and [overheads](ARENA_M65.html). Connected horizontal area rose from 1,853.76 to 3,704.47 in Mostly Open and 3,704.51 in Distributed Cover. Both lie within 0.1% of the 3,707.52 target. | Connected area measures walkable ground for the bake. A crowd can still block a route. |
| Can progression change without replacing movement or placement? | [Population](ARENA_M62_M63.md), [spatial placement](ARENA_M64.md) and [progression](ARENA_M66.md) share admission, reservations, path checks and attack grace. The same director admits Jack. F6 remains available. | A scalar threat cost approximates pressure. A leap into an escape route can be worth more than its nominal cost. |
| Can we compare variants without touching the leaderboard? | [Game Testing](ARENA_M67.md) separates experiments by run ID, configuration and build. The roster change sets `parameters` to `M6.7-jack-v1`. Existing records retain their original revision. | The seed controls the scenario. Compare matching build and input conditions. Physics and scene history can still change later choices. |
| Can an enemy cross a jam without redesigning navigation? | Jack parks his NavMeshAgent, moves his real capsule with the toy, and rejoins the mesh after a committed leap. | The agent stays at takeoff during flight. The arc checks the capsule against scenery at planning and launch. Moving props added mid-flight and the full decorative mesh are outside that guarantee. |

## Night Knit Jack

| Open during grace | Closed before takeoff |
| --- | --- |
| ![Open Jack behind the two blockers](jack/idle.jpg) | ![Retracted head and marked footprint](jack/windup.jpg) |
| **Airborne over the crowd** | **Impact at the mark** |
| ![Extended spring over a Zombunny and Giant Zombunny](jack/leap.jpg) | ![Shockwave with Jack back on the floor](jack/impact.jpg) |

These are player captures with a fixed side camera and the HUD hidden for inspection. The production camera is unchanged.

- **Approach.** Level1 retains the draft's 90 HP, 15 points, weight 12, cost 2, maximum four and 12 s eligibility delay. Eligibility still depends on budget and placement. A scheduled spawn has one second of grace. Jack travels in short ground hops along path corners. Inside 1.65 units he winds up for 0.32 s and deals 8 damage only if the player remains in front, in range and unobstructed.
- **Commit.** Within 11 units Jack tests six bearings around the projected player at a 1.28-unit offset. He needs a clear resting capsule, a complete path and a clear ballistic arc. He marks a fixed 2.35-unit radius for 0.65 s of wind-up plus 1.25 s of normal flight. The head retracts and lid shuts. The spring opens on ascent. The prefab had forced the dormant pose on every animation sample. [JackTackle](../../Assets/Jack/JackTackle.cs) now drives the existing [mechanism](../../Assets/Jack/JackMechanism.cs) directly from attack phase.
- **Cross.** At normalized flight time $u$, the root follows $P(u)=(1-u)S+uL+4Hu(1-u)\hat{y}$ with $H=6$. This keeps both endpoints and adds exactly $H$ at halfway. On each of 16 equal intervals the maximum vertical gap between curve and chord is $H/16^2$, about 0.0234 units. Inflate each capsule sweep by that amount. The sweeps ignore actors and triggers. The airborne capsule becomes a trigger, so Jack can clear mobs without shoving them or doing contact damage.
- **Land.** The existing ShockWave effect accompanies one 15-damage check against the player's horizontal center. A solid barrier at the 0.55-unit test height blocks damage. If an actor occupies the mark, Jack checks twelve nearby resting spots without moving the damage center. If all are blocked he cancels and returns to takeoff. Interruptions and death cancel pending damage. Recovery lasts 0.95 s, with another 3.5 s before a new leap at normal speed.

## Reproducing the checks

```bash
./zt assets
./zt arena full
JACK_CAPTURE=1 ./zt arena jack --reuse
./zt testing
./zt build
```

Close the Editor for this checkout. Use `./zt arena jack` for just the fast checks and a fresh focused probe. The probes use separate player identities. Results are under `Builds/Arena`, `Builds/Testing` and `Builds/Validation`. The optional rendered captures go to `Builds/Arena/views`.

**Jack trial.** In both expanded rooms the probe admits a real Jack through the director with other weights temporarily zero. It stages an 8.5-unit lane, two stationary blockers and a high-health player. Measured rise at about 48% flight was 5.99 units in both rooms. Checks include open and closed poses, airborne capsule and mask, pause, no contact damage, one landing hit, close strike, escape from the fixed marker, tall-wall rejection, cover shielding, agent interruption, midair death, one reward and population release. The fixture shortens the cooldown, moves the player directly for the dodge and disables the agent to simulate interruption. It does not test aiming with a physical input device or every tornado interaction.

**Progression.** Seed 623, 105 active seconds with scripted clears. Entries show admitted actors / peak committed threat. The separate crowded replay with a scripted injury admitted 8 threat in Adaptive versus 13 in Continuous in both rooms.

| Layout | Hybrid | Continuous | Numbered Waves | Adaptive |
| --- | --- | --- | --- | --- |
| Mostly Open | 54 / 10 | 53 / 10 | 42 / 9 | 53 / 10 |
| Distributed Cover | 53 / 10 | 57 / 16 | 39 / 8 | 57 / 16 |

**Game Testing.** Each variant completes the eight-case menu series and replay, including score isolation and a subsequent restart into standard play. In the first comparison, the second ZomBear sometimes appeared at a different point on later reloads, before Jack was eligible. Keep the multi-scene tests for reset and persistence. Compare each Instant/Glow opening in a fresh process with Unity random state initialized to 623. The menu series supplies its first opening and seven additional processes supply the rest. This controls scene history without changing production placement. The eight pairs matched on enemy type, position and arrival time at two decimals, peak live threat and first attack/damage time. There were 30 admissions per variant and 0 / 30 entrance pulses. Jack entered at 12 s in Hybrid, Continuous and Adaptive in both rooms. First damage came earlier from other enemies at 11.80 s in Mostly Open and 11.50 s in Distributed Cover.

**Performance and coverage.** The nine stationary Hybrid spatial runs used seeds 623, 624 and 625 for 65 simulated seconds each. All nine admitted Jack. He appeared once or twice per run. Both expanded layouts passed checks for 24 pickups, eight pursuits and 16 traversal legs each. Split tests covered two, four and three offspring in each layout including Original. The fixed-anchor comparison ran on Original. The fast suite passed 250,000 sampler draws, 22 population assertions and 12,626 progression checks.

| Room | Median frame interval, ms | 95th percentile, ms |
| --- | ---: | ---: |
| Original | 0.548–0.577 | 0.768–0.895 |
| Mostly Open | 0.498–0.557 | 0.757–0.850 |
| Distributed Cover | 0.467–0.525 | 0.655–0.754 |

These ranges cover three runs per room. They measure wall time between headless frames at a simulated 1/60 s step. Other checks ran concurrently. In a separate 36-frame batch fixture with 100 Zombunnies the mean intervals were 1.243 ms for Instant and 1.359 ms for Glow. The fixture rejected actor 101. These samples cannot establish rendered FPS, sustained thermals or the isolated cost of Jack.

**Build and review.** The macOS development player passed local ad hoc signature verification. The 33-asset check reported zero errors and 57 existing lighting warnings. Unity reported 22 build warnings. The captures confirm pose and effect timing in a staged lane. Human play is still needed to judge overlapping markers, the normal camera's framing at the apex, warning time under pressure and the four-Jack cap. No progression tuning or additional roadmap work is included.
