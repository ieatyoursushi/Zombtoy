# M7.1 · Arena inventory and weapon bar

[Approved M7 roadmap](https://chatgpt.com/space/page_f2e8816be1e88191857dbee01175d4ca) · [Play Mode check](../../DevTools/WeaponChecks.cs)

## Configure a run

Open `Assets/Level1.unity` and select **Player → Weapon Inventory → Loadout** before Play.
Keep four positions. Drag one to four distinct definitions from `Assets/Guns/Arena` into any positions.
Clear an entry to leave a gap. Each position keeps its binding, including empty positions.
The first occupied position starts ready. Subsequent selections draw the requested weapon.
For example, with only Shotgun in position 2 and Cryo Pistol in position 4, the run starts on 2.
Keys 1 and 3 have no effect. Use the existing settings menu to change bindings.

| Default position | Weapon | Magazine | Reserve at start / cap | Seconds between shots | Reload (s) | Temporary draw (s) |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| 1 | Machine Gun | 90 | 180 / 540 | 0.10 | 2.2 | 0.20 |
| 2 | Shotgun | 16 | 32 / 32 | 0.80 | 2.5 | 0.30 |
| 3 | Rocket Launcher | 3 | 6 / 24 | 1.50 | 3.0 | 0.50 |
| 4 | Cryo Pistol | 24 | 48 / 144 | 0.25 | 2.0 | 0.15 |

- A draw blocks firing and reloading. Selecting another occupied position immediately replaces the draw.
  The definition uses the clip length when assigned, unless **Override Draw Time** is enabled. Clip playback and new models come later.
- Each weapon has its own shot timer. Time spent holstered counts toward that interval. Pausing freezes the timers.
- **R** starts a magazine reload. An empty active gun also starts one automatically if it has reserve.
  Switching cancels a pending reload before any rounds move. A pickup adds one magazine to every occupied slot's reserve up to its cap, even before first use.
- The bottom bar shows the current bindings, weapon silhouettes and draw or reload progress.
  Each occupied slot shows its own magazine and reserve beneath the icon. The HUD styling is provisional.

## Add a weapon variant

1. Duplicate a definition in `Assets/Guns/Arena` or use **Create → Zombtoy → Weapon definition**. Set a distinct stable ID, name, archetype and icon. Archetype does not constrain the slot.
2. Reuse a firing prefab for tuning changes. For a different spread or projectile, create a prefab variant. Its root needs one `Ammo` and one configured `IWeaponFire` component. Use local position and rotation relative to the player for the muzzle.
3. Tune magazine, reserve, intervals and draw on the definition. The inventory creates fresh instances at run start. The shared asset never holds live ammo or timers.
4. Assign it to a position and run **Tools → Zombtoy → Validate Project** from a clean Level1. The scan checks the inventory, firing configuration and HUD references. Test through Menu → Play → Isometric.

The hitscan prefabs reuse the existing Machine Gun effects. Shotgun performs six fixed traces in one action with one sound, one flash and one shell. Rocket Launcher and Cryo Pistol spawn the project's existing projectiles. The four pixel icons were created for this bar. Level3 keeps its existing scene and legacy shooters. Physical shotgun pellets, shell-by-shell reload, the Armory and magic are later milestones.

## Scripted regression

Use Unity 6000.3.30f1 with Pipeline connected. Start with clean scenes. Follow the [smoke session backup and restore instructions](UNITY_VALIDATION.md).
Open `Assets/Menu.unity`, begin a smoke session, and enter Play Mode. Then run from the project root

```sh
unity command --project-path "$PWD" script eval --file DevTools/WeaponChecks.cs
```

The script invokes the menu buttons, runs the four weapons, checks physical pickup triggers and creates temporary sparse and single-variant rigs. It tests death and reloads Level1 directly. It leaves time stopped for inspection. Exit Play Mode and **End Smoke Session** even on failure. Keep generated lighting changes out of scene saves.

Hands-on checks remain for key presses, held fire, draw feel, sound levels, and the usual results-screen replay route. The script exercises gameplay methods and the physics engine.
