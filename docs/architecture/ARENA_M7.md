# M7 · Arena equipment

## M7.95 · Jack and weapon refinements

The arena still uses one Jack roster entry. Tune **Jack Tackle** on `Assets/Jack/JackInTheBane.prefab`. Night Chance is a fraction per spawn, default 0.5. Both finishes share the existing 75 damage, 2.35 m leap radius and 10 damage ground strike.

| Finish | Trigger | Default effect |
| --- | --- | --- |
| Night Knit | Landing hits the player | Drain up to 150 mana. Freeze movement, sprint and new casts for 2.1 s. Aim, guns, reloads, existing spells and mana regeneration continue. |
| Classic | Strike, landing or mine hits the player | Reduce player damage by 50% for 3 s. Repeated hits refresh this effect. Detached shots and burn ticks use the scale when they hit. |
| Classic | Completed attack leap | Leave a mine at takeoff. It arms after 0.65 s, triggers within 0.83 m and deals 40 damage within 2.2 m. All Classic Jacks share 12 mines. The oldest detonates without shake on overflow. A stepped mine adds 0.16 shake. |

Lock, Track and Lead weights default to 1 each. Lock fixes the marker immediately. Track updates during wind-up and at takeoff. Lead adds up to 0.48 s of motion, capped at 2.8 m. A failed update preserves the last legal marker. All three stop tracking in flight. The ring and blast stay at the marker if the box has to land slightly off-center to avoid another actor.

| Inspector asset | Changes |
| --- | --- |
| `Assets/IceBullet.prefab` | Seek radius grows from 3.4 to 6 m over 0.48 s. Turn rate is 640°/s. Lower Target Bias favors keeping the current target. Motion lead caps at 0.14 s. Hits slow to 60% for 1.5 s. The stronger of ice and vortex controls speed while both are active. |
| `Assets/Guns/Arena/Rocket Launcher.asset` | One round loaded, six spare, 24 reserve cap. A pickup adds three spares. Zero Pickup Rounds on any weapon defaults to magazine size. The insertion follows the 1.35 s reload clock and cancels on swap. |
| `Assets/Rocket 1.prefab` | A direct hit adds 50 to the 120 inner blast. Inner radius is 2.85 m. Outer damage is 65 out to 5 m. Only eligible direct survivors take knockback. The legacy scene also references this blast prefab. |
| `Assets/Guns/Arena/Sniper Rifle.prefab` | Pierce Walls applies to the laser and the hit. The nearest live enemy ends the trace. The HUD still totals ammo. |

Use [the source and render notes](../../ArtSource/Weapons/README.md) for the new visuals. Run `DevTools/RefinementChecks.cs` as a Unity Pipeline script in a Menu smoke session with the shipped six slots. The isolated `validate-arena.sh jack` probes force Classic in Mostly Open and Night in Distributed Cover.

## M7.8 and M7.9 · v2.0 Beta

Standard Isometric uses Continuous with Mostly Open and Instant. Game Testing starts with Hybrid and keeps its independent run history. For a new profile the shipped catalog equips six weapons and three spells. Existing saved slots are respected. Set Weapon Slots on `Assets/Resources/ArenaEquipment.asset` to 4, 5 or 6. The desktop HUD scrolls to keep four visible. Touch shows every slot.

- Shop opens the Armory from the main menu. The subtitle uses the archetype on each weapon definition.
- In Settings, select a binding and press its replacement. Duplicates swap. Save commits volume, mute and control edits. Cancel discards the draft. Spell bindings are in Armory → Spells.
- Shop → Info → Player shows base stats. The health readout is static. Update it if starting health changes. Spells lists the cost and cooldown. The HUD only shows the bar, cooldown fill and bindings.
- Mana starts empty, caps at 1,000 and increases by 10 per second and 30 per kill. A consumed bottle restores up to 250 and awards two points. Kills and bottles flash the bar in proportion to mana gained. Passive regeneration and refunded casts skip the flash.
- Edit Movement Scale in each `Assets/Guns/Arena/*.asset`. Multiply current base speed by the equipped weapon's scale. The other slots contribute nothing. The machine gun sets the 100% reference, rockets reduce speed to 80% and the katana raises it to 115%.
- Call `ExplosionShake.Emit(strength)` once per explosion. Rockets use 0.16, absorbed hits 0.055 and self-destruct 0.12. Shake reaches the main camera anywhere on the map. Impulses stack up to 0.24 and decay over 0.32 s. Rendering restores the camera before movement and aiming.
- WebGL follows browser animation frames. The editor and native player request vSync and set a refresh-rate target with a 120 FPS fallback when refresh data is unavailable.
- The [audio sources](../../ArtSource/Weapons/README.md) document the synthesized effects and the retained clips. The earlier milestone notes below record tuning at the time of each check.

### Combat tuning

| Spell | New profile | Mana | Cooldown | Effect |
| --- | --- | ---: | ---: | --- |
| Tornado | RMB | 700 | 45 s | Pulls lighter enemies into the travelling vortex. |
| Chain Lightning | Q | 350 | 1.5 s | Starts within 16 m, jumps up to 6 m and stuns for 2.25 s. Five hits at most. Damage starts at 80 and retains 75% per link. |
| Arcane Dash | E | 150 | 2 s | Travels up to 6 m. Cover stops the dash. |
| Fire Shield | Available in Shop | 500 | 20 s | Blocks 80% for 6 s. Keeps contact damage and leaves 2.5 s patches that refresh a single burn. |

A saved loadout takes priority over the starter spells. Adjust spell assets in `Assets/Guns/Arena/Magic`. The shield uses the imported flamethrower embers and a transparent dome shader. Lightning gates attacks through EnemyHealth and stops navigation until the timer expires.

Cryo projectiles seek within 1.5–6 m as they travel. Their first three unique hits deal 25, 21 and 18 damage with a slow. Direct rocket hits push survivors up to 3 m along the NavMesh. Blast immunity and Resist Impact are separate. Giant Hellephant and Titan Zombunny resist knockback. JackTackle owns both Jack attacks. The ground strike has a 0.19 s swing, 0.25 s recovery and the regular 0.1 s decision delay. The duplicate EnemyAttack is disabled.

The Info grid indexes the catalog's guide models in ArmoryGuide order. WeaponPreview copies just the model geometry, transforms and materials. Optimized rigs use their bind mesh. ArenaTouch assigns fingers independently to the stick, aim, fire and tap targets. The WebGL wrapper keeps the 16:10 play area and prompts portrait users to rotate.

### Build and deploy

Use Unity 6000.3.30f1 with Web Build Support and Python 3. Run `./zt build webgl` with a saved project. An open Editor uses Unity Pipeline and its build report. A closed checkout uses the pinned Editor in batch mode. `./zt build` still builds the macOS smoke player. The web build uses gzip with decompression fallback.

The packager verifies gzip integrity, WebAssembly and Unity data signatures. Upload the entire `Builds/Beta20/Zombtoy-2.0-Netlify` directory with `index.html`, `_headers` and `Build/` at the site root. The sibling ZIP has the same root structure. Keep the headers for native gzip handling. Use HTTP for a local preview. WebGL skips requests to the developer’s localhost leaderboard. The results screen uses the local score and the leaderboard keeps its error view. Native builds retain the existing service integration.

## Earlier checks

Unity 6000.3.30f1 on macOS, Built-in renderer. Start in Menu in a [smoke session](UNITY_VALIDATION.md). Run each check in Play Mode from the project root with `unity command --project-path "$PWD" script eval --file DevTools/ShotgunChecks.cs --timeout 60`, substituting the relevant script. Each starts in Menu and pauses the last frame. Stop Play and end the smoke session afterward. Editor smoke sessions isolate Game Testing records from the ordinary history. These scripts invoke game code, button callbacks and physics. They do not certify physical input or audio.

## M7.2 · Shotgun

Game Testing, Hybrid, Mostly Open, seed 623. ShotgunChecks passed a four-target line (20, 10, 5, 0), full first-hit damage at 7.5 m, expiry before 9 m, cover, close Zombunny kill after switching and interrupted reloads. The separate pump and barrel are in the [original Blender source](../../ArtSource/Weapons/README.md). One blast consumes one shell for nine pellets at 19 m/s over 34 degrees. Six shells at 1.2 s intervals give 150 potential damage/s while loaded. A dry tube must cycle and insert a shell, giving a minimum of 1.7 s and about 106 potential damage/s from empty. These are ideal rates before misses. HUD numbers remain visible on every slot.

A Unity editor-only missing CanvasGroup in the Game Testing entry was fixed by using Unity object truthiness. The test disables enemy navigation before creating off-map targets.

## M7.3 · Gun lineup

LineupChecks passed in Distributed Cover, Hybrid, seed 623. The machine gun keeps the Player FBX mesh and GunMaterial. Switching hides the fixed renderer and leaves its flashlight mounted. Its muzzle burst uses the existing EffectTexturesAndPrefabs MuzzleFlash. Rocket and ice shots retain their original projectiles, with new model movement and shot lighting. Each gun has a dedicated draw clip and adjustable recoil. The draw test caught and corrected zeroed vertical clip channels. All four ready muzzle positions matched within .01 m. The interrupted launcher consumed no ammo. The standard WeaponChecks also passed again.

## M7.4 · Armory

Open Armory in Menu, choose a weapon, drag the preview, then choose a slot. Reassigning a carried gun swaps positions. Unequip leaves a gap. Cancel discards the draft. Save loadout writes stable IDs to equipment.json under the application's persistent data directory. Catalog entries live in Assets/Resources/ArenaEquipment.asset. Valid slots survive a missing ID. A missing or entirely unusable loadout falls back to the original four.

ArmoryChecks passed all four 360-degree drag sweeps, preview bounds, uniqueness and last-weapon guard. A detached skinned gun had invalid geometry in the preview. MachineGunPose.asset now freezes the original Player/Gun pose with SkinnedMeshRenderer.BakeMesh and retains its original 650 vertices, UVs and GunMaterial. Screenshots confirmed all four rendered models. After stopping and restarting Play from Menu, AgainChecks passed the saved Shotgun in 2 and Cryo Pistol in 4, a zero-score results exit and Again with restored magazines. Run the two checks in sequence, restarting Play between them. They use the isolated smoke save.

## M7.5 · Mana and Tornado

ManaChecks passed in Game Testing, Hybrid, seed 623. All 10 enabled mana points in Mostly Open and 9 in Distributed Cover had complete NavMesh paths. Both layouts retained 10 health and 14 ammo positions. The blue bottle uses the local RPG Pack Bottle_Mana prefab with its original particle systems under a centered trigger. Full mana leaves a bottle in place. Mana starts at zero, regenerates at 1/s, adds 25 on collection and defaults to 3 per enemy. A duplicate lethal hit paid once with and without Tornado. Replay reset mana and timers. Spending 60 on Tornado and refilling to 100 left its independent 10 s timer locked. Pausing froze the clock. Scene loading time is excluded.

## M7.6 · Spell loadouts

In Menu → Armory → Spells, choose a spell and assign it to any of the three slots. The slot keeps its binding. Select Bind and press a supported key or mouse button. Reserved controls are rejected. Picking another spell slot's input swaps the two bindings. Save loadout commits both tabs. Empty spell slots are valid, including all three at once.

| Default control | Spell | Mana | Cooldown | Effect |
|---|---|---:|---:|---|
| Right click | Tornado | 60 | 10 s | Pulls lighter enemies into a moving vortex |
| Q | Chain Lightning | 35 | 3 s | Starts at 80 damage and retains 75% per jump, up to five targets |
| E | Fire Shield | 40 | 12 s | Halves incoming damage for six seconds and burns nearby enemies |
| Equip in Armory | Arcane Dash | 15 | 2 s | Moves up to six metres toward the cursor, through enemies and up to cover |

Tune the individual assets under `Assets/Guns/Arena/Magic`. Each left-hand tank tracks one cooldown. The player also needs enough shared mana to pay for a cast. Setting a cooldown to zero permits repeat casts while mana lasts.

SpellChecks passed all four full combinations in Game Testing across both layouts. It exercised binding swaps and reserved keys, independent cooldowns, unchanged weapon selection, 80/60/45 chain hits, shield mitigation and damage, and Replay. A first Dash test with movement disabled missed a regression that snapped the player back on the next physics step. The revised test keeps movement enabled and checks the landing after multiple physics steps. PlayerMovement now uses the current Rigidbody position. OverrideChecks passed a 0.94 s draw override and overlapping zero-cooldown Tornado casts. The first vortex to expire no longer releases a target still held by another. SpellCapture checked a lethal Chain Lightning hit and the full mana reward.

For manual review, try a sparse loadout and restart the player. Check the three cast inputs while moving and switching guns, listen for reload and fire cues, and compare mana income in a full wave. The scripted checks exercise game code and callbacks. Physical input, sound and balance still need hands-on review.

## M7.65 · Expanded equipment

Start at Menu → Armory → Weapons → Next page. Select any of the three new weapons, assign it to a slot and save. The default loadout still starts with the original four. Set **Weapon Slots** on `Assets/Resources/ArenaEquipment.asset` to 4, 5 or 6 before starting Play. A fresh five-slot layout adds the Flamethrower. Six adds the Sniper Rifle. The Katana is available in the collection at every width. Existing saves retain their positions and leave newly available slots empty. Shrinking the limit ignores out-of-range positions until a new save replaces them.

The HUD always shows four positions. At six slots, selecting 1 shows 1–4, selecting 2 shows 2–5, and selecting 3 through 6 shows 3–6. The window follows the latest selection and stops while paused. The extra keys are 5 and 6. They are reserved for weapons only while their positions are enabled. Key F remains the flashlight. The cyan bar immediately above health shows shared mana. The three compact spell tanks retain their cooldown fill and bindings. Dimmed icons indicate that the spell cannot be cast.

| Item | Movement relative to Machine Gun | Starting tuning |
|---|---:|---|
| Machine Gun | 100% | Original hitscan and ammo |
| Shotgun | 96% | Nine pellets, one shell per blast |
| Rocket Launcher | 80% | 3 loaded, 6 spare, 1.3 s interval, 2.45 s reload |
| Cryo Pistol | 108% | Original freeze projectile |
| Flamethrower | 93% | 60/180 fuel, six pulses/s, 13 damage per contact, 44° cone over 4.25 m |
| Sniper Rifle | 88% | Six total shots, 300 damage, 38 m trace, 2.8 s reload, one round per pickup |
| Katana | 115% | Unlimited sweeps, 82 damage over 132° within 2.35 m every 0.62 s |

Movement Scale on each definition multiplies walking and sprinting equally. Burn hits deal 9 damage every half second. Contact extends a single burn on each target for about two seconds. Switching weapons leaves the burn running. The sniper line turns green on a clear body hit. Its counter combines the loaded round and spares. Reloading never changes that total. The Katana can sweep multiple enemies and shows no ammunition.

### Balance assumptions

The sniper can sustain about 107 damage/s before misses. The Machine Gun averages about 97 damage/s with its current magazine and reload. The Flamethrower delivers about 96 damage/s per enemy while held on target before refueling. The Katana reaches 132 damage/s with continuous contact, at the cost of fighting within melee range.

The launcher keeps the existing rocket explosion prefab, ammunition and Zomclown immunity. A direct hit combines 50 impact and 99 inner damage. The outer blast deals 50. The prior three-shot cycle took about 6 s. At 5.05 s it now averages about 89 direct damage/s plus any splash, up from 75. The projectile sweeps the grip-to-muzzle path and each physics step. Arena splash checks body colliders to avoid granting full damage when only a proximity trigger overlaps the inner radius. These are calculated rates for initial tuning. Full-wave play determines whether to keep them.

### Reproduction

Run `DevTools/ExpandedChecks.cs` as described above. The script uses an isolated smoke save, exercises each width in Game Testing, Hybrid, Mostly Open, seed 623 and checks slot assignment, movement, HUD, cover, burn, pickups, reloads and launcher damage. It uses the real Clown prefab for the immunity check. The test works with either the default Chain Lightning cooldown or a tuned value. Start regular gameplay from Menu. For an audio check, try a quick switch while holding the Flamethrower, cancel a launcher reload and listen for the two fireball layers on Fire Shield.
