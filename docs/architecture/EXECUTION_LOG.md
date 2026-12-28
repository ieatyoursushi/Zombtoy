# Zombtoy Plan Execution Log

**Purpose:** the running checklist for executing [`ZOMBTOY_PRINCIPAL_ENGINEER_PLAN.md`](ZOMBTOY_PRINCIPAL_ENGINEER_PLAN.md).
Designed to survive session breaks: every item is a checkbox, every owner-gate is explicit, and
"Where execution stopped" at the bottom is always current.

**Legend:** `[ ]` todo · `[x]` done · `[~]` in progress · 🧑 **owner gate** (confirmation required) · 🤖 agent-executable

**Started:** 2026-07-12 · **Branch at start:** `feature/Titan-Zombunny` @ `441cae5b` (6 ahead of `master`, 0 behind)

---

## Branch strategy (DECIDED — see §B for reasoning)

Target end-state: **`master` is the trunk; feature branches are short-lived and deleted after merge.**

Historical integration order (completed in M1–M4; see the PR #25 trap):

1. `feature/Titan-Zombunny` → merge into `master` (clean fast-forward, PR #28)
2. **Retarget PR #25 base → `master`** *(must happen before any branch deletion)*
3. Land PR #25, then delete `feature/player-inventory-&-weapon-system-refactor`
4. **Only then** delete `feature/core-architecture-refactor` (it is currently PR #25's base)
5. Delete `origin/highscore_backend` (historical)

> ⚠️ **TRAP FOUND 2026-07-12 (corrects plan §4/M4):** `gh pr view 25` reports
> `baseRefName: feature/core-architecture-refactor`. Deleting that branch — which the plan lists as a
> safe M4 cleanup — **would auto-close PR #25 and orphan the AmmoSystem work.** Retarget first, delete last.

---

## M0 — Session-start housekeeping 🤖

- [x] Read plan + re-verify git state
- [x] Diagnose PR #28 `BLOCKED` → cause is `REVIEW_REQUIRED` only; `master` is **not** branch-protected, so the owner can merge directly
- [x] Discover PR #25 base-branch trap (above)
- [x] Create this execution log
- [x] Commit pending docs (principal-engineer plan, inspector audit, index rows, checkpoint/branch-audit updates)
- [x] Back up local-only commit `39e7efe6` to `origin` (it existed on one machine only)
- [x] 🧑 Merge-policy decision: repo ruleset "Build" requires 1 approving review (unsatisfiable solo) → **owner chose per-PR `--admin` merges**, ruleset kept for its no-deletion / no-force-push protections

## M1 (tail) — Validate & merge PR #28 ✅ COMPLETE

- [x] Rotation-freeze fix implemented + batchmode-validated (`b993e60a`)
- [x] 🧑 **OWNER GATE 1 — play-test PASSED** (2026-07-12): rotation never freezes, crosshair tracks, boss fires, console clean
- [x] 🤖 Merged PR #28 into `master` (`2fb46f2a`, admin-merge)
- [x] 🤖 Deleted `feature/Titan-Zombunny` local + remote
- [x] 🤖 CODE_MAP/checkpoint status reconciled in M5 (2026-10-30)

**Rollback:** revert the merge commit; branch content survives in git.

## M2 — Land inventory/ammo work (PR #25)

*Prereq: M1 merged.*

- [x] 🤖 Push local-only `39e7efe6` to origin (data-loss protection — done early, out of order, deliberately)
- [x] 🤖 Retarget PR #25 base → `master`
- [x] 🤖 **Rebase abandoned in favour of cherry-pick** — see finding below. Branch reset to `master` + 2 cherry-picks (`4eb3bc5d`, `e95508ea`); safety branch `backup/inventory-pre-rebase` holds the original
- [x] 🤖 Batchmode compile after cherry-picks: **exit 0, zero CS errors**; Titan boss files + crosshair verified intact
- [x] 🧑 **OWNER GATE 2b — AmmoSystem disposition: DROP the unwired half** (owner decision 2026-07-12). Removed in `ab3db9c9` with rationale in the commit message; recoverable from history + `backup/inventory-pre-rebase`
- [x] 🤖 Re-verified compile after removal (exit 0, 0 errors; a transient `CS2001` was a stale gitignored `.csproj` reference, self-healed on regeneration)
- [x] 🤖 Force-pushed rebuilt branch (`--force-with-lease`); PR #25 title/body rewritten to the reduced scope
- [x] 🧑 **OWNER GATE 3 — play-test weapons PASSED** (see recorded result below)
- [x] 🤖 PR #25 merged and both branches deleted (`2087409a`)
- [x] 🧑 **OWNER GATE 2 — stashes: LEAVE ALONE for now** (owner decision); revisit all three during M4

### 🔍 M2 findings (2026-07-12) — these change M2's stated scope

**1. Rebase was the wrong tool.** `git rebase --onto master d40b4eb2` tried to replay the entire Aug-2025
core-refactor commit (`58d2d99b`), conflicting in MusicManager/TagManager/REFACTOR_PLAN — because most of the
branch's history is patch-*similar* but not patch-*identical* to master's cherry-picked copies.
**Cherry-picking the 2 real commits onto master produced zero conflicts.** The feared `EnemyProjectile`/camera
conflicts never materialized: those files were merely *stale tree state* on the old branch, not changes the
commits made. `dca3ac3c` "Initial plan" is an empty Copilot placeholder — dropped.

**2. PR #25 is two different things, and only one of them is wired:**

| Part | Wired? | Verdict |
|---|---|---|
| `Ammo.cs` gains `CanShoot()` / `TryShoot()` / `CanReload()`; `Pistol`, `RocketLauncher`, `PlayerShooting` refactored to call them instead of poking `ammoScript.ammo` directly | **YES** — modifies the live `Ammo.cs` (27 live instances) and live weapon scripts | **Keep.** This is the in-place house pattern (same as `Inventory.cs`) and is the real value of the PR |
| `IProjectile.cs` | **YES** — `Rocket` and `IceBullet` both implement it (2 live implementors) | **Keep** — earned per plan §4's "interface with a wired implementor stays" |
| `AmmoSystem.cs` (123 l) + `AMMO_REFACTOR_SUMMARY.md` | **NO** — zero scene/prefab refs, zero code refs; its own header says "works alongside existing Ammo.cs" | **Recommend drop** — it is a *new* dormant parallel class, precisely what standing rule #1 (wired-in-same-PR) and ADR-002 forbid. Merging it would repeat the 2025 mistake the Cull exists to undo |
- [x] 🧑 Stash review explicitly deferred; preserve all three without applying them (see M4)
- [x] 🧑 **OWNER GATE 3 — weapons play-test PASSED** (2026-07-12)
- [x] 🤖 Admin-merged PR #25 (`2087409a`); deleted feature branch + `backup/inventory-pre-rebase`
- [x] 🤖 CODE_MAP rows updated in Cull, stale surrounding claims corrected in M5

**M2 COMPLETE.** Note: with #25 merged, `feature/core-architecture-refactor` is no longer any PR's base —
the M4 deletion is now unblocked.

**Final decision:** keep the existing `Ammo` component; the unwired `AmmoSystem` was dropped (ADR-006).
**Rollback:** revert merge commit.

## M3 — The Cull (one deletion PR, zero behavior change)

*Prereq: M1 + M2 merged (#25 touches `ProjectileWeapon`/`IFirearm`).*

Pre-flight (must all pass before any deletion):
- [x] 🤖 GUID census run → all delete-targets **0 scene/prefab refs**, except the two known scene-edit cases
- [x] 🤖 String-form reference grep (`Type.GetType`, `SendMessage`, `AddComponent("…")`) → all located and stripped
- [x] 🤖 GUID-checked both debuggers

### 🔍 Cull pre-flight findings — 3 corrections to plan §8-M3 scope

1. **`vectorTest` is in THREE scenes, not one.** Plan said "remove from Level1"; census found it in
   `Level1`, `Level2`, **and** `Level3` (identical fileIDs — the scenes were copied). It sits on a dedicated,
   already-inactive object named **"coordnate spawner test"** (Transform + vectorTest only), so the whole
   GameObject is removed rather than just the component.
2. **`ScoreManagerDebugger` IS WIRED** (`Menu 1.unity`) → **KEEP**, per the plan's own conditional
   ("keep if wired for debugging"). Only `ScoreDebugger` (0 refs) gets deleted.
3. **`IProjectile`'s `IWeapon`/`ISpell` mention is in a COMMENT only** — no code dependency, so deleting
   `ISpell`/`IPlayerWeapon`/`IFirearm` cannot break the interface we're keeping.

Also confirmed: `Assets/Prefabs/Player.prefab` still 0 scene refs → safe to delete.

Delete files (plan §8-M3): `Core/GameStateManager.cs`, `Core/GameStarter.cs`, `Core/ComponentCache.cs`,
`Managers/GameOverManager.cs`, `Player/PlayerHealthRefactored.cs`, `Player/PlayerHealthProxy.cs`,
`Player/PlayerInputManager.cs`, `Player/PlayerMovementRefactored.cs`, `Weapons/WeaponSystem.cs`,
`Weapons/WeaponManager.cs`, `Weapons/RaycastWeapon.cs`, `Weapons/ProjectileWeapon.cs`, unwired interfaces
(`IFirearm`, `ISpell`, `IPlayerWeapon`, + `IProjectile` if no live implementors), `vectorTest.cs`,
`Assets/Prefabs/Player.prefab` — **all with their `.meta` files**.

- [x] 🤖 Strip reflection probes from `HealthPotion.cs`, `AmmoItem.cs`, `EnemyManager.cs` (all 3 done — live code is now simpler)
- [x] 🤖 Delete `ScoreManager` dead GameStateManager log-block + GameStarter comment
- [x] 🤖 Remove `OnNetworkEvent`/`NetworkEvent` from `GameEvents.cs` (ADR-008) + rescope its doc-comment to ADR-004
- [x] 🤖 Write `Assets/Editor/CullSceneCleanup.cs` — does both scene edits via the **Unity API** (safer than hand-editing YAML across 3 scenes); deleted again at the end of the Cull
- [x] 🧑 Owner closed the Unity editor
- [x] 🤖 Ran `CullSceneCleanup.Run` → removed 3 `vectorTest` objects (Level1/2/3) + 1 `PlayerMovementRefactored` component (Level1 Player); 3 scenes re-saved by Unity itself
- [x] 🤖 Deleted the full file list (17 scripts + `Player.prefab`, all with `.meta`)
- [x] 🤖 Deleted `Assets/Editor/CullSceneCleanup.cs` + its folder
- [x] 🤖 Batchmode compile → **exit 0, 0 CS errors, no missing-script warnings** (a first pass showed 17 transient `CS2001` stale-`.csproj` entries; the gitignored project file regenerated clean, same self-healing pattern as M2)
- [x] 🤖 **Result: 73 → 56 scripts, 7,369 lines deleted, zero remaining references to any culled class**
- [x] 🤖 CODE_MAP updated — the 🔴 Dormant tier is gone; every listed script is wired
- [x] 🧑 **OWNER GATE 4 — missing-script sweep PASSED** (2026-07-12)
- [x] 🧑 **OWNER GATE 5 — full playthrough PASSED** — behavior identical after deleting 7,369 lines. **This validates the wiring-census methodology end-to-end** (plan §14's stated purpose for the Cull)
- [x] 🤖 Merged as PR #31; branch deleted
- [x] 🤖 Issue #3 closed; #16 received the Cull resolution comment during M4

**M3 COMPLETE.**

**Expected:** ≈ −2,300 lines, ~15 files. **Rollback:** single revert (one PR).

## M4 — Repo & product hygiene

- [x] 🤖 Deleted tracked Node backend (1,430 files, **−533,876 lines**) — PR #32. **Dependabot alerts: 5 → 0** ✅
- [x] 🤖 Untracked + gitignored C-backend build artifacts (kept on disk locally)
- [x] 🤖 Deleted `feature/core-architecture-refactor` (local + remote)
- [x] 🤖 Deleted `origin/highscore_backend`
- [x] 🤖 **Repo is now a single `master` branch, local and remote** — the "what work exists where" question is closed
- [x] 🧑 **GATE 6 — dreamlo: KEEP BOTH clients for now.** `HighScores.cs` (dreamlo) stays wired in `Menu 3` alongside `Leaderboard.cs`; it works without a local server, which is convenient mid-development. **Revisit trigger:** when the leaderboard UI gets real work, or before any public release — two clients writing to different stores is a known, accepted wart until then
- [x] 🧑 **GATE 7 — `Level2.unity`: DELETED.** Not in Build Settings, no code references, and its EnemyManager spawn table was serialized empty (would spawn nothing). Build indices unaffected — it was never in the list. Recoverable from git history
- [x] 🧑 **GATE 8 — Titan: SCENE-PLACED** (confirms current setup; no change needed). Bosses are scripted set-pieces, not spawn-table entries. Trigger-gated activation deferred to M6 boss polish
- [x] 🧑 **GATE 9 — multiplayer: NOT NEAR-TERM.** Confirms **ADR-008** as written: no networking provisions in client code; finish the single-player loop first. Revisit only via a dedicated ADR
- [ ] 🤖 Stashes: all 3 still parked (owner deferred). `stash@{0}`/`stash@{1}` are pre-Cull inventory experiments whose surrounding code has since changed substantially — expect them to be dropped rather than applied; `stash@{2}` is a small `workflow.md` addition

## M5 — Tooling refresh and Unity verification (2026-10-30)

- [x] Shared two-pass event scanner: 19 events; real method bodies; no file-order dependency
- [x] Two-pass interface classification; deterministic output; failures propagate
- [x] Remove invented lifecycle callbacks/order; label source-analysis limits
- [x] 20 scanner/regression tests passing
- [x] Regenerate six diagrams (PlantUML, SVG, PNG) and two reports; rendered core/event-health diagrams inspected
- [x] Seed ADR-001…008, correct Ammo/singleton facts, reconcile current status docs
- [x] Add editor-only validation/build/snapshot/prefs commands and shell runner
- [x] Untrack four old Python bytecode files and ignore future caches
- [x] Unity asset validation/compile: 33 scenes/prefabs, 0 errors; 57 legacy lighting warnings retained
- [x] macOS standalone development build: Succeeded, 0 errors, 12 legacy warnings
- [x] GUI smoke: movement/turning and Titan range/crosshair/projectiles — owner-assisted pass
- [x] GUI smoke: four weapons, reload/empty/pickups; spawns and score — owner-assisted pass
- [x] GUI smoke: pause/resume, death/results/leaderboard with temporary backend — owner-assisted pass
- [x] Restore original PlayerPrefs (all ten keys independently verified) and stop test backend; Unity closed
- [x] Inspect final diff; publish [PR #34](https://github.com/ieatyoursushi/Zombtoy/pull/34); use the authorized admin merge after all milestone checks pass (GitHub has no CI checks configured)

**M5 COMPLETE.** Gameplay verification was owner-assisted; the computer-use input limitation is recorded below.

See [UNITY_VALIDATION.md](UNITY_VALIDATION.md) for commands, evidence and limits.

## M5.5 — Unity 6 migration (2026-12-14)

- [x] Isolate `codex/m55-unity6` from PR #34 at `f0f70a64` and re-establish the 2022 baseline.
- [x] Install Unity 6000.3.30f1 and Windows Mono alongside 2022. Record owner-approved terms acceptance.
- [x] Migrate packages, importer data and six object lookups. Verify graphics, input and scene order.
- [x] Restore ambient lighting after the screenshot comparison exposed a darker first-person room.
- [x] Repeat M5 checks and 46 scripted checks on both engines. Produce local macOS and Windows players.
- [ ] Owner review of physical input, sound, visuals and feel before accepting the migration.

## M6+ — Features resume (§9 rules apply)

Boss polish → balancing pass (fix the double-speed quirk inside it) → one of shop (#21) / camera (#22) / single-scene flow (#19).

---

## §A — Historical Gate 1 checklist (passed)

Open `Assets/Level1.unity`, press Play, and check:

1. **Rotation never freezes.** Walk toward and away from the Titan while moving the mouse — the player must keep facing the cursor at all times, especially crossing in/out of the boss's range ring (~13 m: SphereCollider r=3 × boss scale 4.5).
2. **Crosshair behaves.** A red square appears on the ground when you enter range, trails toward you (deliberate lag), disappears when you leave range. **The level floor must never move or vanish.**
3. **Boss attacks.** Rockets fire from `ShootPoint` every ~2 s toward where the marker sits; they explode and damage on hit.
4. **Console is clean.** No NullReferenceExceptions; specifically no `[EnemyTargetShooting]` error about groundTarget.
5. **Rest of the level still works** — regular enemies spawn (EnemyManager was re-enabled), score counts, player can die.

**Result:** owner passed this checklist; PR #28 was merged.

## §C — Historical Gate 3 checklist (passed)

PR #25 changed how **every weapon decides whether it can fire**. `Pistol`, `RocketLauncher`, and
`PlayerShooting` now call `Ammo.TryShoot()` / `CanShoot()` instead of checking and decrementing `ammo`
themselves. Behavior should be identical — this checklist is looking for off-by-one or reload-state bugs.

Open `Assets/Level1.unity`, press Play, and for **each of the 4 weapon slots** (number keys):

1. **Fires and consumes ammo** — the counter decrements by exactly 1 per shot (not 0, not 2).
2. **Stops at empty** — firing halts at 0; no shots "for free" at zero ammo.
3. **Reload works** (R): counter refills, and you **cannot fire mid-reload**.
4. **Rocket launcher specifically** — rockets still spawn, fly, explode, and damage (its call site changed most).
5. **Ammo pickups** still increase totals correctly.
6. **Console clean** — no NREs from `Ammo`/`Pistol`/`RocketLauncher`/`PlayerShooting`.

Also confirm the **boss still works** (regression check on the Titan merge): crosshair tracks, rockets fire,
rotation never freezes.

**Result:** owner passed this checklist; PR #25 was merged.

## §B — Branch strategy reasoning

| Branch | State (verified 2026-07-12) | Action |
|---|---|---|
| `master` @ `ce956b05` | Trunk; unprotected; tip is itself a "WIP" commit | Becomes the real trunk once #28 lands |
| `feature/Titan-Zombunny` @ `441cae5b` | 6 ahead / 0 behind → **clean fast-forward**; PR #28 open, MERGEABLE | Merge → delete |
| `feature/player-inventory-&-weapon-system-refactor` | PR #25 open; **base = core-arch branch (wrong)**; 1 local-only commit (now backed up) | Retarget to master → rebase → merge → delete |
| `feature/core-architecture-refactor` | PR #2 merged Aug 2025; 25/26 commits patch-identical in master → fully integrated | **Delete LAST** (PR #25's base until retargeted) |
| `origin/highscore_backend` | Pre-refactor historical | Delete |

**Why this shape:** the repo's branches accumulated because work was cherry-picked to master while branches
stayed standing — which is exactly what made "what work exists where" unanswerable after 8 months. Trunk +
short-lived branches removes that question permanently. After the rebase in M2, both live branches share
`master` as their base, which is the "same base" outcome the owner asked for.

---

## Historical M5 handoff

**2026-10-30 — M0–M5 complete. M6 has not started.**

Publication: [PR #34](https://github.com/ieatyoursushi/Zombtoy/pull/34), from
`codex/m5-tooling-and-validation` onto `master` `a98be89a`; return to `master` after merge and remove the
short-lived branch. Implementation checkpoints: `705309c1`, `12d9399c` (generic-MonoBehaviour regression
and build evidence), and `e117a569` (completed owner-assisted smoke evidence). The PR contains the final
documentation closure; GitHub records its merge commit. No conflicts or failing remote checks were
reported; the one-review rule uses the owner's existing per-PR admin-merge decision.
The three stashes remain untouched. Owner decisions remain: both leaderboard clients kept,
Level2 deleted, Titan scene-placed, multiplayer not near-term. M6 is out of scope.

### Verified evidence
- 20 Python tests pass; 19 events agree across both reports; repeated source generation is byte-identical.
- Six diagrams rendered; core/event-flow/event-health images inspected in the session.
- Unity compiled the editor utility and inspected 33 scenes/prefabs: 0 validation errors, 57 unresolved
  legacy lightmap-parameter references retained as lighting warnings (`assets.json`).
- macOS player build succeeded: 0 errors, 12 warnings (`build.txt`, `build.log`).
- Temporary .NET backend used `/private/tmp/zombtoy-validation/backend/zombtoy.db`;
  root/POST/GET verified with seed score 123. The completed run submitted 190; Menu 3 visibly displayed
  both 190 and 123. Real backend database is untouched. The temporary listener has been stopped.
- Computer Use opened Unity, invoked Tools > Zombtoy > Begin Smoke Session, opened Menu via the
  native picker and entered Play mode. Snapshots recorded the running scene twice per second.
- Owner reply: **“Pass — completed that run”** for the requested movement/aim/Titan, four-slot weapon,
  reload, pause/resume, death/results/leaderboard checklist. This is a **human-assisted pass**.
- 115 Level1 samples contain 115 distinct player positions and rotations; Titan range/marker states
  agree in all samples (83 true/true, 32 false/false). Floor remained active at `(3.59, -0.01, -9.69)`.
  Reload states and player/enemy projectiles were observed; the run ended at 14 kills and 190 points.
  Results and the separately opened leaderboard were inspected visually. Targeted GUI-log inspection
  found no NullReferenceException, MissingReferenceException, ArgumentException, IndexOutOfRangeException
  or C# compile errors. This does not establish an exhaustive absence of runtime faults.
- After exiting Play, End Smoke Session restored prefs. An independent plist comparison verified the
  original existence and values of all ten project score/audio keys (`prefs-verification.json`).
  Unity is closed; all three deferred stashes remain unchanged.

### Concrete GUI limitation
Computer-use clicks on the running game's PLAY button did not advance Menu after repeated attempts.
The owner's physical click DID advance it to Menu 4 (confirmed in chat and snapshots), distinguishing
this from a broken PLAY button. Automated ISOMETRIC click likewise did not advance Menu 4.
Editor menus/shortcuts work; owner input supplied the gameplay portion. No direct weapon/menu methods
were invoked to simulate a pass. Half-second snapshots missed a distinct fourth active ammo path and
a paused frame; those brief actions, pickup behavior and the full input checklist rely on the owner's
confirmation. Unattended gameplay-input verification remains unsupported in this setup.

Evidence directory: `/private/tmp/zombtoy-validation/`: `assets.json`, `assets.log`, `build.txt`,
`build.log`, `gui-editor.log`, `play.jsonl`, `latest-play.json`, `smoke-summary.json`,
`prefs-verification.json`, `prefs-restored-20261030-220850365.json` and `Build/Zombtoy.app`.
Screenshot evidence is in this chat's computer-use tool results. Temporary files are local evidence,
not durable repository artifacts; the findings above preserve their useful conclusions.

**Outstanding failures:** none in the required checks. Known limits: 57 legacy lighting warnings,
12 build warnings and the runtime synthetic-input limitation above. No gameplay source, scene,
prefab or serialized gameplay setting was changed by M5.

**Exact next command:** `git status --short --branch`, then `git log -1 --oneline` and `git stash list`.
Confirm clean `master` contains PR #34 and the three deferred stashes are still parked. M5 has no
remaining implementation or owner gate. For the next session, choose one M6 gameplay feature with the
owner, then create a fresh short-lived branch from updated `master`; do not restart architecture cleanup.

## Where execution stopped

**2026-12-14 · M5.5 ready for owner playtesting.** The local migration branch remains unmerged.
[Migration details, rollback, builds and checklist](UNITY_6_MIGRATION.md) supersede the M5 handoff above.
The Unity 6 scan matched the baseline's 33 assets, zero errors and 57 lighting warnings. The macOS
development build had 13 warnings versus 12 in 2022. The ad hoc signed release launched and displayed
Menu. Automated pointer clicks still did not advance PLAY. Windows x64 was cross-built only.

Both disposable players passed 46 scripted checks. Results and leaderboard data reached separate
temporary SQLite databases. Local high-score keys were absent after relaunch on both engines.
No gameplay fix was made for this baseline issue. The original checkout, Editor and three stashes
remain intact. The next step is the owner checklist on `Builds/M55/macOS/Zombtoy.app` in the migration
worktree. Keep M6 tooling, Codex integration and the revamp separate pending acceptance.

## M6.5 · Level1 layout review

From `48a5f2d6`, the isolated `codex/m65-arena-expansion` branch now has two matched rooms and the original comparison option. See [measurements and reproduction](ARENA_M65.md) and the [overhead comparison](ARENA_M65.html). Measured connected areas were 3704.474 and 3704.506. Both expanded rooms passed the large-body pursuits, physical circuits, pickup and spatial regressions. The universal player and launchers are local under `Builds/M65`. The rendered checks used the separate probe. Hands-on review of both layouts remains open.

## Phase one · Arena and Night Knit Jack

The [benchmark and reproduction guide](PHASE_ONE.md) covers M6.5, M6.6, M6.7 and Jack in Level1. This supersedes the earlier Arena review checkpoints. Further numbered milestones are on hold. Preserve the phase one measurements when comparing changes to the roster.

## M7.1 · Inventory and working weapon bar

The approved [M7 roadmap](https://chatgpt.com/space/page_f2e8816be1e88191857dbee01175d4ca) resumes numbered work after phase one. [Setup and reproduction](ARENA_M71.md) covers the Level1 migration from `72a0ead2` and the temporary draw values.

- Unity 6000.3.30f1 compiled successfully. Validate Project passed all 37 scenes and prefabs with zero errors and the 57 known lighting warnings.
- The Menu → Play → Isometric script passed default and sparse loadouts, a temporary variant, pickups before first draw, projectile launches, shotgun ammo and traces, draw interruption, pause, reload cancellation, death and a direct Level1 reload. Persistent MusicManager, EnemyManager and ScoreManager warned about discarding duplicate instances on reload. No manager lifecycle changes were made.
- Local evidence in `Builds/M71` includes the validation report and default and sparse HUD captures. Physical input, listening, full results navigation and a standalone player remain unverified. Level3 received asset validation only.

## M7.2–M7.6 · Arena guns, Armory and magic

The [equipment guide](ARENA_M7.md) records the settings and checks for each milestone. Work started from the M7.1 update that moves magazine and reserve counts beneath each weapon slot. All five milestones share the codex/m7-arena worktree. Level3 retains its legacy inventory.

- Unity 6000.3.30f1 on macOS passed project validation across 43 scenes and prefabs with zero errors and 57 existing lighting warnings. The editor checks began in Menu and used isolated smoke saves. Original preferences were restored.
- WeaponChecks, ShotgunChecks, LineupChecks, ArmoryChecks with AgainChecks, ManaChecks, SpellChecks and OverrideChecks passed. The original off-map test setup emitted NavMesh errors until the fixture disabled navigation before activation. The direct scene reload still warns about duplicate persistent managers. Normal movement caught a Dash snap-back that the earlier stationary test missed. Both layouts passed with movement enabled after the fix.
- The first universal Mac build succeeded with 20 compiler warnings, including obsolete WWW usage and unused fields. The build also stripped the emission keyword from 20 Standard gun materials marked EmissiveIsBlack. Clearing that flag preserved all 20 keywords through the second build. The incremental build reported zero errors and zero warnings. The first build's compiler warnings still apply.
- The locally signed Intel and Apple silicon player passed strict signature verification. The ignored Builds/M7 folder contains the app, both build reports, validation report, check results and screenshots. Gameplay evidence comes from the editor. Standalone gameplay, physical controls, listening and full-wave balance remain unverified.

## M7.65 · Expanded arena equipment

The [equipment guide](ARENA_M7.md) records the slot setting, combat tuning and reproduction steps. Unity 6000.3.30f1 on macOS passed validation twice with 49 inspected scenes and prefabs, no errors and the 57 existing lighting warnings. Original smoke preferences were restored.

- ExpandedChecks passed the main menu Armory and Game Testing with four, five and six slots. Confirmed the moving four-slot window, sparse expansion, speed multipliers, text-free mana fill, three spell keys, melee arc, cover, six fuel pulses in a second, lingering burn, precision targeting, bolt reload and single-round pickup.
- The first splash check found 99 damage at an outer target. A detection sphere intersected the inner blast. Filtering for bodies produced 149 direct, 99 inner, 50 outer and 0 on a Clown. A second shot into a Clown triggered the existing absorption effect without damaging its neighbour. Test targets now keep muted audio sources enabled.
- WeaponChecks, LineupChecks and SpellChecks passed, including replay and independent spell timers. The local Chain Lightning asset had a one-second cooldown during testing. Its committed default is three seconds. The test now reads the active tuning.
- Built the universal Mac app and verified its local signature. The player build had zero errors and 11 existing compiler warnings. Local files in Builds/M765 include the player, validation and build reports, Armory previews and combat captures. Editor automation exercised calls, physics and UI callbacks. Physical input, listening to the in-game mix, standalone gameplay and full-wave balance still need hands-on review.

## M7.7 · v2.0 WebGL

Preserved the six-slot catalog and player balance edits. Standard Isometric now runs Continuous. Kept the separate Game Testing selectors and the existing leaderboard integration. Reworked Settings and Armory, added costs and a Player tab, replaced mismatched cues and added distance-sensitive explosion shake. See [the equipment notes](ARENA_M7.md) for tuning and packaging.

Unity 6000.3.30f1 passed ReleaseChecks, ManaChecks, SpellChecks and ExpandedChecks. The first mana run found a cached 3-mana reward. Serializing 30 on all ten base enemy prefabs fixed the reward in both layouts. The project scan passed 49 scenes and prefabs with 57 legacy lighting references still unresolved. The initial clean export reported 20 compiler warnings. The final incremental WebGL export reported zero errors and warnings.

Chrome over localhost served the package using its Netlify header rules. Checked the six-slot Armory, Spells, Player, Settings, standard Continuous play, switching to the sniper, firing the flamethrower and Game Testing in Hybrid with seed 623. No live deployment or leaderboard service verification. The Netlify ZIP contains eight files and matches the packaged folder.

Unity Pipeline references used for editor validation and WebGL export include connectivity.md and commands/{scripts,capture,editor-lifecycle-and-observability,build-and-compilation}.md.

### M7.7 follow-up

Reproduced a WebGL stall after a 15-point death in Chrome. A scoreless quit reached Results. The browser build now skips the development leaderboard HTTP client and uses the existing error view for the leaderboard. Results still display local score, kills and high score. The native client is unchanged. A repeat 15-point death and a 25-point pause exit reached Results. Again and the return to Menu worked. A log message about posting a score is emitted before the WebGL stub, without sending a request.

ReleaseChecks now verifies actual listener gain over multiple frames and at zero SFX. Chrome's Web Audio meters confirmed music stayed active while machine gun fire went silent at 0% effects. Blink matches the M7.65 audio file. Regenerating the other five synthesized effects reproduced their original bytes. Shop uses the Play frame, Cryo lists both properties and camera shake no longer uses distance. WebGL compiled with 11 warnings in unchanged files and zero errors.

Used Unity Pipeline connectivity.md and commands/{build-and-compilation,scripts,editor-lifecycle-and-observability,capture}.md. Editor smoke preferences were restored after the test.

## M7.8 · Combat and Info

Saved the in-editor tuning before applying the balance pass. Jack's Inspector leap damage and spell cooldowns remain intact. The duplicate EnemyAttack is disabled so JackTackle owns ground attacks. At 1.85 m Jack landed two strikes totalling 20 damage over 1.12 s. CombatChecks passed 25/21/18/0 damage, speed changes while slowed, 3 m push, heavy immunity flags, stun and recovery, shield mesh, delayed burn and non-stacking. SpellChecks passed all loadout combinations. ManaChecks passed both layouts, rewards, cooldowns and reset. The project scan passed 49 scenes and prefabs with the same 57 legacy lighting references.

The Info preview test opened every item and enemy entry with no live EnemyHealth instances. Older optimized models needed their bind meshes rendered without bones. The final orientation and catalog were inspected in Chrome.

## M7.9 · Mobile and WebGL beta

The open-Editor path of `./zt build webgl` exported WebGL through Unity Pipeline and packaged a Netlify directory and ZIP. The closed-Editor path uses WebBeta.Build and was not exercised. Used connectivity.md and commands/{build-and-compilation,scripts,editor-lifecycle-and-observability,capture}.md from the installed Unity Pipeline documentation.

Chrome on localhost used the package headers. Tested the desktop bar, the new starter spells, player and enemy information and Cryo firing. With an 844 × 390 mobile viewport, a three-contact gesture moved, aimed and fired together. Switched from slot six to two, paused, quit, reloaded and tapped Arcane Dash. A 390 × 844 viewport showed the rotate prompt. These were browser emulation checks. Hardware performance, mobile Safari and a live Netlify deployment remain unverified.

## M7.95 · Jack and weapon refinements

Validated in Unity 6000.3.30f1 on macOS using a separate copy of the Desktop master checkout at 8525fa3c plus local changes. The main editor had an unsaved scene. The isolated project had its own Library. Compared changed gameplay assets byte for byte after validation.

- [x] Asset validation inspected 52 scenes and prefabs with zero errors. The 57 existing unresolved lightmap parameter references remain.
- [x] Ran the 28 assertions in `DevTools/RefinementChecks.cs` in editor Play Mode from Menu through Isometric. Checked freeze, spell locks and crosses, mana, pause, weapon availability, damage scaling, rocket reload motion and cancellation, pickup counts, blast tiers, survivor push, sniper wall penetration, Cryo homing, three unique hits, cover and ice/vortex expiry. Smoke preferences restored.
- [x] Built the isolated macOS arena probe. The Mostly Open run forced Classic and the Distributed Cover run forced Night Knit. Both passed. These exercise a single spawn slot, lock and dodge, tracking or prediction, landing, strikes, interruption, reward and release. Classic also forced the cap down to one to check retirement and a subsequent stepped detonation. Night checked mana loss and cast lock. The first run exposed an incorrect Classic model reference. The corrected prefab points to the root.
- [x] Arena checks passed 22 assertions, 12,626 progression checks and 250,000 spatial draws. Reviewed the [Unity asset render](../../ArtSource/Weapons/OrdnancePreview.png) and listened to the three isolated cues.
- [ ] Physical input, in-game mix, play balance and WebGL/mobile performance remain untested. No release files were updated.

### Local model trial

Each model received one local API request with an 8,192-token context. Qwen3.5 4B was already loaded. Its 2.7 s response supplied three straightforward reload cases. Its sniper cap was invented and it skipped the launcher pickup boundary. The implemented checks use the actual 24-round cap and compare both weapons. Qwen4-35B-A3B took 24.2 s to load, 10.0 s to review JackTackle and 0.6 s to unload. Used its observations on stale facing and marker writes. Launch already revalidates the arc, and its suggested cooldown change was unnecessary. The final implementation also restores the last valid marker on a rejected arc. No generated code was applied directly. Both tasks took longer in isolation after prompt preparation and review. Other work overlapped some of the wait. The trial did not measure account usage.
