# Arena models

Regenerate a single model from the repository root using Blender 5.2.3 LTS.

```sh
blender -b --factory-startup --python-exit-code 1 -P ArtSource/Weapons/create.py -- Shotgun
```

The script also accepts Launcher and Cryo. Keep any hand edits separately before regeneration. Every body and moving part has its origin at the grip. The source uses metres and +Y forward. Trial FBX files beside the editable sources use baked transforms. Unity imports these muzzles along negative Z. The visual prefabs rotate their rigid mesh children 180 degrees around Y. Preserve the Unity meta files when replacing FBX and Finish textures. Standard materials use the generated finish with tinted albedo and emission.

The new geometry and finish patterns were made for Zombtoy. Existing local package assets remain under their original licenses. WarFX provides the icosphere mesh and ChamferZone provides WPN_cal_12G_shell. They are referenced from the original imports under Assets/JMO Assets and Assets/Imported. No third-party source files were added or relicensed.

The arena also reuses the project's existing MuzzleFlash from EffectTexturesAndPrefabs, Bottle_Mana from RPG Pack and the Cartoon FX effects CFX3_Hit_Electric_C_Air, CFX3_Fire_Shield and CFX3_MagicAura_B_Runic. Keep the imported prefab dependencies and their licenses with the project.

## M7.65 sources

The same script builds Flame, Sniper and Katana. Each has a separate editable Blender file, FBX and finish texture. Regenerate the three with the same command and `-- Flame Sniper Katana`. Keep the Standard materials' emission enabled and the lightmap flag set to None. The jet and burning target use WarFX's WFX_FlameThrower Looped and WFX_Fire SmallFlame (No Smoke). The Katana crescent and targeting line are drawn at runtime.

For M7.7, run `python3 ArtSource/Audio/effects.py` from the repository root to regenerate Arc, Bottle, Latch, Select and Unsheathe in Assets/Audio/Arena. The script synthesizes each cue from tones and filtered noise with seeded timing. It replaces the earlier Cryo and Magic layers for lightning and pickups. Blink uses the original M7.65 Poofsound and pitched Magic mix for Arcane Dash.

The following M7.65 effects still use project samples. Blade sweep uses Poofsound and block. Rifle crack layers shotgun shot with Player GunShot. Rifle bolt and Rocket breech layer the gun cock sound over shotgun reload and MachinegunRel respectively. Igniter combines MachinegunRel with FireShoot1. The Flamethrower loops FireLoop1. Fire Shield references both original Clown fireball clips directly. Existing source licenses still apply.

## M7.95 · Ordnance

![Unity render of the mine, launcher, flake and comet](OrdnancePreview.png)

Run `blender -b --factory-startup --python-exit-code 1 -P ArtSource/Weapons/ordnance.py` from the project root to regenerate the original rigid meshes. Back up hand edits first. The meshes share one origin in the source for separate use in Unity. Copy the reviewed FBX into `Assets/Guns/Arena/Art`, preserving the importer metadata. Its material slots use the existing Launcher, Shotgun and Cryo Standard materials. Keep the Round, Comet, Flake and GrinMine prefab orientations. The launcher preview uses the same Round mesh with its socket at (0, 0.09, 0.95). The render shows the parts at different scales for inspection.

JackRatchet, JackSpring and JackSiphon in `Assets/Audio/Arena` are original one-shot effects generated with Sound for this update. The mine reuses the arena explosion sound and Jack's shock wave.
