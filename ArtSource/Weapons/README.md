# Arena models

Regenerate a single model from the repository root using Blender 5.2.3 LTS.

```sh
blender -b --factory-startup --python-exit-code 1 -P ArtSource/Weapons/create.py -- Shotgun
```

The script also accepts Launcher and Cryo. Keep any hand edits separately before regeneration. Every body and moving part has its origin at the grip. The source uses metres and +Y forward. Trial FBX files beside the editable sources use baked transforms. Unity imports these muzzles along negative Z. The visual prefabs rotate their rigid mesh children 180 degrees around Y. Preserve the Unity meta files when replacing FBX and Finish textures. Standard materials use the generated finish with tinted albedo and emission.

The new geometry and finish patterns were made for Zombtoy. Existing local package assets remain under their original licenses. WarFX provides the icosphere mesh and ChamferZone provides WPN_cal_12G_shell. They are referenced from the original imports under Assets/JMO Assets and Assets/Imported. No third-party source files were added or relicensed.

The arena also reuses the project's existing MuzzleFlash from EffectTexturesAndPrefabs, Bottle_Mana from RPG Pack and the Cartoon FX effects CFX3_Hit_Electric_C_Air, CFX3_Fire_Shield and CFX3_MagicAura_B_Runic. Keep the imported prefab dependencies and their licenses with the project.
