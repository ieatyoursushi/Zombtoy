# M7 · Arena equipment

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
