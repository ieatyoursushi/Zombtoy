# Zombtoy Code Map — every C# script, what it does, and whether it actually runs

Current-status corrections: **2026-12-14**, branch `codex/m55-unity6`. Original wiring census: 2026-07-12. Wiring status comes from GUID tracing
across every `.unity` scene and `.prefab` (not from filenames or comments). For the deep audit behind
these labels see [`docs/reexploration/CURRENT_STATE.md`](reexploration/CURRENT_STATE.md).

**Status legend**
- 🟢 **Active** — wired into a shipped scene/prefab, or a static/runtime path that provably executes
- 🟡 **Transitional** — partially wired, mid-migration, or toggled per-scene
- ⚪ **Legacy support** — old-style code that is still what actually runs the game
- 🧪 **Debug/experimental** — scratch or diagnostic code

> **The Cull (M3) completed 2026-07-12.** The dormant parallel layer from the Aug-2025 refactor —
> 17 scripts, ~2,300 lines of C# plus a stale prefab — has been **deleted**, along with the reflection
> shims that live code carried for it. There is no 🔴 Dormant tier in this map any more: the deleted replacement layer no longer compiles into the game.
> Individual activity labels below retain their original wiring evidence; source presence alone does not prove execution. Deleted code lives in git history (see ADR-003); rebuild triggers are
> in the plan's §10. Script count: 73 → 56.

Level1 uses the [arena equipment system](architecture/ARENA_M7.md) on the player. Level3 still uses its legacy weapon setup.
Both use the existing player health, game events and scoring systems.

---

## Assets/Scripts/Core — new architecture layer

| File | Status | What it is |
|---|---|---|
| `GameEvents.cs` (155 l) | 🟢 | Static event hub (19 declared events: health, score, enemy lifecycle, game state). The one piece of the refactor that is fully live — legacy and new code both publish/subscribe through it. Includes `SafeInvoke` + subscriber-count debug helpers. |
| `Singleton.cs` (107 l) | 🟢 | Generic `Singleton<T>` base for managers. **Deliberately does not auto-create instances** — a manager that isn't placed in a scene stays dormant. This single design choice explains most of the "written but never ran" refactor code. |

*Culled 2026-07-12: `ComponentCache.cs`, `GameStateManager.cs`, `GameStarter.cs`. A minimal scene-placed
`GameFlow` gets written when issue #19 (single-scene game flow) actually starts — see plan §10.*

## Assets/Scripts/Player

| File | Status | What it is |
|---|---|---|
| `PlayerMovement.cs` (60 l) | 🟢⚪ | **The movement/rotation owner in Level1.** Survival-Shooter-style: WASD via rigidbody + mouse-ray turning against the Floor layer (`Turning()` — the raycast at the heart of the 2025 rotation-freeze bug, fixed 2026-07-12). |
| `PlayerHealth.cs` (234 l) | 🟢⚪ | **The live health system** (Level1/2/3): health + stamina + sprint + death, publishes `GameEvents.PlayerHealthChanged/PlayerDeath`. Still the god-object the refactor plan complained about, but it's what runs. |
| `PlayerShooting.cs` (130 l) | 🟢⚪ | Raycast gun logic. Lives on the gun prefabs (`Assets/Guns/Machine Gun`, `MultiShot`, `Shotgun 1`) — not scene-level, so a scene GUID grep misses it. Now gates firing through `Ammo.TryShoot()`. |

*Culled 2026-07-12: `PlayerMovementRefactored.cs` (also removed as a disabled component from Level1),
`PlayerHealthRefactored.cs`, `PlayerHealthProxy.cs`, `PlayerInputManager.cs`. `PlayerHealth` is now the
sole health system — evolve it **in place** (extract `PlayerStamina`, move UI writes to a binder) when a
feature next touches it; never as a parallel rewrite (ADR-002).*

## Assets/Scripts (root) — legacy gameplay + camera + items

| File | Status | What it is |
|---|---|---|
| `Inventory.cs` | ⚪ | Legacy weapon switching in Level3. |
| `Ammo.cs` | 🟢 | One magazine, reserve and reload timer per arena weapon. The legacy rig still uses local input and text. |
| `AmmoItem.cs` | 🟢 | Refills the player's inventory on contact and returns the spawn point to its manager. |
| `HealthPotion.cs` | 🟢 | Health pickup. |
| `Pistol.cs`, `RocketLauncher.cs`, `reloadCheck.cs` | ⚪ | Legacy shooters and reload flags. |
| `TornadoLaunch.cs`, `IceBullet.cs`, `flashlight.cs` | 🟢 | Legacy Tornado input, Cryo projectile and flashlight. |
| `Rocket.cs` (226 l) | 🟢⚪ | Player rocket projectile (implements `IBlast`): spherecast collision, inner/outer blast radii, `blast_immunity` handling. Watch-out: speed is applied twice in `FixedUpdate` (quadratic in the inspector value) — same quirk in `EnemyProjectile`. |
| `Tornado.cs` (207 l) | 🟢⚪ | Tornado spell projectile (pull + damage). |
| `EnemyProjectile.cs` (134 l) | 🟢 | Boss/clown projectile (`EnemyProjectile.prefab`, `EnemyRocket Variant.prefab`). Straight-line flight, no homing — it never touches player rotation. |
| `EnemyShooting.cs` (114 l) | 🟢 | Ranged attack used by `Clown.prefab` (audio + projectile spawn). |
| `EnemyTargetShooting.cs` (~92 l) | 🟢 | **Titan boss ground-target attack** (on `Titan Zombunny.prefab`): crosshair lerps to the player while in `range`, then fires `EnemyRocket Variant` at the marked point. Hardened 2026-07-12 (null-guards; refuses a collidable Floor-layer `groundTarget`). |
| `range.cs` (29 l) | 🟢 | Trigger-sphere "player in range" flag (used by boss/clown attack scripts). Lowercase class name is legacy style. |
| `EnemyRegen.cs` (28 l), `SelfDestruct.cs` (90 l), `MiniClown.cs` (16 l), `SpawnClown.cs` (61 l) | 🟢 | Enemy support behaviors (regen, exploding zomduck via `IBlast`, clown minions — SpawnClown registers spawns with `GameEvents`/`TransientEnemyRegistration`). |
| `CamerFollow.cs` (24 l), `CamerPOV.cs` (47 l) | 🟡 | Camera follow/POV scripts wired in Level1; part of the unfinished camera work (issue #22, "partial" per `ce956b05`). Note the typo'd names. |
| `CameraMovement.cs` (75 l), `FirstPersonMovement.cs` (52 l) | 🟡 | First-person/alternate-view experiments tied to the same issue; wiring varies by scene. |
| `Pause.cs` (74 l) | 🟢⚪ | Pause menu (contains a classic `GameObject.Find`). |
| `Keybinds.cs`, `KeybindText.cs`, `Sensitivity.cs` | 🟢 | Keybinds manages settings, input preferences and display pacing. KeybindText and Sensitivity are legacy helpers. |
| `SFXManager.cs` | 🟢 | Legacy slider adapter. MusicManager owns the in-game listener mix. |
| `HighScores.cs` (67 l) | 🟡⚪ | **Old** leaderboard client (dreamlo.com third-party service). Still wired in `Menu 3.unity` *alongside* the new `Leaderboard.cs` — one of them should eventually be retired. |
| `zombieCount.cs` (18 l) | 🟢⚪ | Legacy zombie-count UI text (new equivalent: `UI/ZombieCountBinder`). |

## Assets/Scripts/Managers

| File | Status | What it is |
|---|---|---|
| `ScoreManager.cs` (352 l) | 🟢 | `Singleton<ScoreManager>`, persistent, event-driven scoring. The GameOver save path did not run on death in either [M5.5 comparison](architecture/UNITY_6_MIGRATION.md). Scene-placed in Level1/3 → genuinely live. |
| `EnemyManager.cs` (622 l) | 🟢🟡 | `Singleton<EnemyManager>`, weighted-table enemy spawner and **the only spawner in Level1**. Was toggled off in the committed scene during boss testing; re-enabled 2026-07-12. The Titan is *not* in its spawn table (scene-placed instead). |
| `ItemManager.cs` (61 l) | 🟢 | Item spawn management (Level1 ×2). |

*Culled 2026-07-12: `GameOverManager.cs` — the game-over flow players actually see runs through legacy paths.*

## Assets/Scripts/Enemy

| File | Status | What it is |
|---|---|---|
| `EnemyHealth.cs` (279 l) | 🟢 | On every enemy prefab. Health/death/sinking + score, attribute system (`blast_immunity`), publishes `GameEvents.EnemyKilled/Damaged/Destroyed`. The main legacy↔new bridge on the enemy side. |
| `EnemyMovement.cs` (54 l) | 🟢⚪ | NavMesh chase-the-player (with `GameObject.Find`). |
| `EnemyAttack.cs` (91 l) | 🟢⚪ | Contact damage on the player. |

## Assets/Scripts/Weapons — Level1 inventory and firing

| File | Status | What it is |
|---|---|---|
| `WeaponInventory.cs` | 🟢 | Validates four to six positions, spawns occupied slots and owns input, draw, reload, fire timing and death handling. |
| `WeaponDefinition.cs` | 🟢 | One asset per weapon in `Assets/Guns/Arena`. Defines the firing interface used by the prefabs. |
| `HitscanFire.cs`, `ProjectileFire.cs` | 🟢 | Resolve a single paid shot through traces or a spawned projectile. |
| `PelletFire.cs`, `Pellet.cs` | 🟢 | Launch the shotgun spread and track travel, cover and unique hits per pellet. |
| `SweepFire.cs`, `EmberBurn.cs` | 🟢 | Katana sweep, flame cone and lingering burns. |
| `ArenaAim.cs`, `PrecisionFire.cs` | 🟢 | Body and cover filters, targeted sniper line and single-hit trace. |
| `WeaponMotion.cs` | 🟢 | Draw and animate the equipped gun. |
| `EquipmentCatalog.cs` | 🟢 | Resolve, validate and save weapon IDs, spell IDs and spell inputs for the Armory and arena. |
| `Interfaces/IBlast.cs` | 🟢 | Earned interface — implemented by `Rocket` and `SelfDestruct`, consumed by `EnemyHealth.TakeDamage`. |
| `Interfaces/IProjectile.cs` | 🟢 | Earned interface (landed with PR #25) — implemented by `Rocket` and `IceBullet`. |

*Culled 2026-07-12: `WeaponSystem.cs`, `WeaponManager.cs`, `RaycastWeapon.cs`, `ProjectileWeapon.cs`,
`IFirearm.cs`, `IPlayerWeapon.cs`, `ISpell.cs`. M7.1 introduced `WeaponDefinition` for the original four configurable Level1 guns.*

## Assets/Scripts/Magic

| File | Status | What it is |
|---|---|---|
| `SpellDefinition.cs`, `SpellSlots.cs` | 🟢 | Spell assets and keyboard or mouse binding rules. |
| `SpellBook.cs`, `ManaItem.cs` | 🟢 | Per-run mana, kill rewards, bottle pickups, cast input and cooldowns. |
| `SpellActions.cs`, `TornadoPull.cs` | 🟢 | Spell effects and shared ownership of targets held by overlapping vortices. |
| `SpellBar.cs` | 🟢 | Shared mana and slot cooldown indicators. |

## Assets/Scripts/UI

| File | Status | What it is |
|---|---|---|
| `Armory.cs` | 🟢 | Loadout draft, rotating 3D preview, spell costs, bindings, base player stats and save controls. |
| `MenuSheet.cs` | 🟢 | Shared menu backdrop and UI controls. |
| `../ExplosionShake.cs` | 🟢 | Camera shake for rockets and enemy explosions. |
| `WeaponBar.cs` | 🟢 | Level1 slot icons, bindings, active weapon, reserve and draw or reload progress. |
| `MusicManager.cs` (450 l) | 🟢 | `Singleton<MusicManager>`, persistent, inspector-driven alternating background/lobby music (Sep 2025 rework). |
| `ScoreTextBinder.cs` (38 l), `ZombieCountBinder.cs` (31 l) | 🟢 | Event-driven UI binders (the "new way" — subscribe to `GameEvents`, update text). |
| `Result.cs` (78 l), `ResultStandalone.cs` (148 l), `ResultsButton.cs` (68 l) | 🟢 | Results/score screens; `ResultStandalone` exists specifically to work when the ScoreManager singleton isn't present. |
| `Scene.cs` (30 l), `Index3Scene.cs` (27 l) | 🟢⚪ | Scene-navigation button helpers. |
| `MuteButton.cs` (33 l) | 🟢 | Audio mute toggle. |

## Assets/Scripts/{Utility, Debug, Server}

| File | Status | What it is |
|---|---|---|
| `Utility/TransientEnemyRegistration.cs` (19 l) | 🟢 | Registers spawned objects without `EnemyHealth` into the enemy-count events (added by `SpawnClown` at runtime). |
| `Debug/ScoreManagerDebugger.cs` (90 l) | 🧪🟢 | Score-persistence diagnostic — **wired in `Menu 1.unity`**, so it survived the Cull. (`ScoreDebugger.cs` was unwired and was deleted.) |
| `Server/Leaderboard.cs` (225 l) | 🟢 | **Current** backend client (HttpClient → .NET backend on `localhost:3000`; wired in `Menu 3.unity`). Also defines `RequestPacket`. |

## Outside Assets/ (for orientation)

| Path | Status | What it is |
|---|---|---|
| `Backend/ZombtoyBackend/` (.NET 8) | 🟢 | The real backend: ~100-line Minimal API + SQLite/EF Core, 3 endpoints. Its README is accurate. |
| `Backend/ZombtoyBackend-C/` | 🧪 | Educational C re-implementation (mongoose + SQLite). Self-contained; not analyzed in depth by owner instruction. Build artifacts and the local database are ignored; sources and docs remain tracked (M4). |
| `DevTools/Diagrams/` (Python) | 🟢🧪 | Regex-based C# static analysis → PlantUML diagrams + event-health reports. Independent of the game; M5 refreshed the generators and snapshots; diagrams describe source references only. |
| `DevTools/shell_scripts/` | 🟢 | `open-unity.{sh,fish}`, `project-stats.sh`, `lint-code.sh`. |

---

## Reading this map when you add features

- **New gameplay code today** should follow the *live* patterns: publish/subscribe via `GameEvents`,
  scene-place any `Singleton<T>` manager you add, and evolve the existing player/weapon components in place.
- **Wired-in-same-PR (standing rule #1).** A script not referenced by a scene, prefab, or live code path
  in the PR that adds it does not merge. No parallel versions, no `*Refactored` twins. This rule is what
  the Cull existed to enforce — don't rebuild what it removed.
- **Keep this map honest:** update the relevant row in the same PR that adds, deletes, or re-statuses a
  script. A doc that contradicts runtime is a bug (plan §9 rule #5).
- **Trust wiring over names**: lowercase legacy names (`range`, `flashlight`) are live and load-bearing.

## Editor verification

`Assets/Scripts/LegacySkyLighting.cs` registers at runtime and refreshes skybox probes on Level1 and Level3 load to match Unity 2022 lighting.

`Assets/Editor/ZombtoyValidation.cs` is an Editor-only, menu/batchmode-invoked tool for asset inspection, play snapshots, preference preservation and macOS builds. See [UNITY_VALIDATION](architecture/UNITY_VALIDATION.md). The legacy Node backend was deleted in M4.
