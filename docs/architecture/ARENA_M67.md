# M6.7 · Game Testing and experimental records

[Design plan](page://page_fa806943e7c88191ab2ce514bdff027c) · [Mathematical specification](page://page_7dd2a43d35a48191a579e057302ea9a1) · [M6.6 policies](ARENA_M66.md)

The measurements below describe M6.7 before Jack joined the roster. See the [phase one benchmark](PHASE_ONE.md) for the new parameter revision, fresh-process comparison and updated results.

## Play

From the repository root on macOS, build once with `./zt build`. Run `./zt play`, choose Play and then choose **Game Testing** below the two existing game modes. The panel starts with Hybrid, Mostly Open, Instant and seed 623. It accepts any signed 32-bit integer. **Start Test** loads the same Level1 scene. A TEST badge remains visible during play. Death or Exit on the pause menu opens Test Results. Replay keeps the settings and seed with a fresh ID. Change Test reopens the selectors. Main Menu leaves testing. Open Records opens the local experiment folder.

The standard Isometric route still starts empty with Hybrid, Mostly Open and Instant. First Person uses its existing scene. Selecting the defaults in Game Testing still creates an experiment. The Editor's non-default policy and layout overrides and non-default player flags also use isolated scoring. The two historical comparison switches are outside the testing matrix.

```bash
./zt play                         # Standard selection and Game Testing menu
./zt play waves cover glow        # Choose Isometric to launch this experiment
./zt play hybrid                  # Explicit settings also opt into testing
./zt play --offline               # Skip automatic score server startup
./zt open                         # Editor only
./zt server                       # Optional separate foreground server
```

The player launcher uses .NET 8, curl and the existing SQLite backend. It checks the greeting and score endpoint on localhost port 3000. An existing matching server stays running. Otherwise the script builds and starts the backend for this checkout, waits for readiness, waits for the macOS player to exit and stops only the child it owns. Keep the terminal open. The database belongs to the server's working directory, normally `Backend/ZombtoyBackend/zombtoy.db`. A separate worktree can have its own local leaderboard. The server log is `Builds/ScoreServer.log`. The offline flag skips startup, leaving the standard game's existing HTTP client behavior intact. Directly opening the app, Editor startup, builds and automated checks do not start a server.

## Run ownership and data

The configuration is Θ = (kind, policy, layout, entrance, seed, parameter revision). Kind follows the entry route. The experiment space has 4 × 2 × 2 = 16 choices for each seed. `GameTestingMenu` creates immutable `RunConfiguration` before scene activation. `ArenaLayout.Awake` starts the run and chooses the bake. `EnemyManager` supplies the seed to the existing roster and `EncounterDirector` consumes the mode. No gameplay policy changes are required for Glow.

`ArenaRun` keeps the configuration until the player leaves results. It records the first attack attempt separately from first damage on the roster's active clock. A negative value means no event was observed. Committed threat includes reservations. Live threat counts active actors. The experiment log is `GameTesting/runs.jsonl` beneath `Application.persistentDataPath`. Each line contains a new ID, UTC start, build version and GUID, revisions, choices, seed, duration, reason, score, kills, population and threat peaks, counts for ordinary arrivals, children, expired and cancelled children, placement deferrals, wave, attack and damage times, effect counts and frame timing. Timing uses active frames and Unity's unscaled frame delta. Child cancellation details also remain available in the existing roster log.

Finish records the reason once, resolves outstanding work and appends a single JSON object. Repeated finish signals do nothing. Failed writes are reported in the results screen and never redirected to standard scoring. A forced process kill can prevent finalization. `ScoreManager` preserves the standard in-memory state and guards high-score updates, backup deletion, saves and fallback reads. Both results components bypass experimental submissions. The request client provides a final guard. Normal scoring keeps its existing storage and network routes.

## Entrance experiment

Instant leaves the toy unchanged. Glow applies to ordinary entries whose skinned mesh intersects the live camera frustum at activation. The test uses frustum intersection, so an object behind furniture can qualify. M6.4 placement still uses the fixed reference view. Glow begins after the normal reservation and activation, with the complete silhouette present. No extra random draws, colliders, lights, waiting periods or attack grace are introduced. Children retain their existing split presentation.

`EntranceGlow` raises the material's emission through a renderer property block for 0.55 scaled seconds. Intensity follows 1 − smoothstep(0, 1, elapsed/0.55). Toys without an emission map use a temporary material with the diffuse texture as the mask. The original material and property block are restored on disable. Pausing freezes the pulse.

## Validation on Unity 6000.3.30f1, Apple M3 Max

```bash
./zt checks
./zt assets
./zt arena policies
./zt testing
TESTING_CAPTURE=1 ./zt testing --reuse
```

Use a closed checkout when building probes. The seven-scene player starts from Menu under the separate identity `local.zombtoy.testingprobe`. The probe invokes real uGUI button actions. The rendered capture path adds screenshots to `Builds/Testing/screens`. Only reuse a probe built from the same code. The matrix uses a graphics device because shader properties are unavailable in Unity's graphics-free player.

- Two fresh processes run the same eight policy/layout combinations in the same order, one per entrance. A single alternating process showed an occasional different second spawn position on later scene reloads. Matched process starts control for prior scene history. The seed alone cannot guarantee identical physics across arbitrary plays.
- Each 12.8 s opening uses seed 623 and a stationary high-health player. The probe widens the live view to cover the arena without changing placement. All eight pairs matched on types, horizontal positions and admission times at two decimals, peak live threat, first attack and damage. There were 36 arrivals per variant, with zero Instant pulses and 36 Glow pulses. First attacks were at 11.8 s in Mostly Open and 11.5 s in Distributed Cover.
- A separate replay fixture suspends normal pacing and raises the budget to the 100-actor hard cap. It places 97 offscreen toys, reveals a final group of three and verifies rejection of actor 101. Offscreen activations produced zero effects. Peak visible effects were zero and three respectively. Two 36-frame batch samples averaged 1.63 and 1.32 ms for Instant and 1.35 and 1.52 ms for Glow. These short runs do not establish a performance advantage or the cost on other hardware.
- A synthetic kill scores 900 against a stored high of 400. Five preference keys survive reset, death, pause exit, replay, menu return and a fresh player launch. Test builds fail on an attempted score POST. Each series verifies exactly nine distinct records including replay. A subsequent standard run saves 550 in the disposable preference store. The probes never need the production server.
- The existing eight M6.6 progression/layout runs, 12,626 policy checks, 22 population assertions, 250,000 sampler draws and 33 asset checks passed. There are still 57 legacy lighting warnings. The development build passed local signature verification.

The checks cover functional isolation and controlled entrance comparisons. Human assessment of shot readability, pickups, crowd pressure, escape routes and balance belongs to the next playtest. M6.8 and later milestones are on hold.
