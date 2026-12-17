# Jack-in-the-Bane | M6.1

Open `Assets/Jack/JackInTheBane_Showcase.unity` and enter Play mode. The nine-second cycle begins with the box closed. Select Loop, Dormant, Wind-up, Reveal or Idle with 1–5. Space restarts the cycle. P toggles pause. Drag to turn, scroll to zoom, L changes the lighting, H hides the controls, and Tab cycles through five size comparisons and back to solo. Escape closes the standalone viewer.

The linked prefab is visual only. JackMechanism animates seven rigid FBX parts in Unity. The cap, face and ruff move together. The compressed figure scales down into the box. The Blender source contains editable geometry in collections with the lid closed. Concept.png shows the open design. The spring motion and glow effect run in Unity. JackShowcase and its camera supply the halo and stage.

## Reproduction

- Use Blender 5.2.3 LTS. From the worktree root, `blender -b --factory-startup --python-exit-code 1 -P ArtSource/Jack/create.py` regenerates Jack.blend, Jack.fbx and Concept.png beside the script. Preserve hand edits before regenerating. Copy the approved FBX to Assets/Jack/Jack.fbx, keeping its existing meta file.
- In Unity 6000.3.30f1 with Pipeline, save open scenes first. Run `unity command script eval 'JackWorkshop.Make();'` only to regenerate the scene, materials, scale models and prefab. It replaces generated assets. For normal viewing open the saved scene directly.
- Reference meshes are static snapshots of this project's Zombunny, ZomBear, Hellephant, ZomDuckk and Clown prefabs with their original materials. No gameplay scripts or AI are instantiated. The source prefabs remain unchanged.
- In solo Play mode, `unity command --timeout 100 script eval --file ArtSource/Jack/record.cs` captures a camera turn, without UI, to Builds/Jack/Frames. Encode with `ffmpeg -framerate 30 -i Builds/Jack/Frames/%03d.jpg -pix_fmt yuv420p -vcodec libx264 -crf 16 Builds/Jack/Reveal.mp4`.
- On macOS, exit Play mode and use `unity command build run --confirm true --output-path Builds/Jack/Jack-in-the-Bane.app --scenes '["Assets/Jack/JackInTheBane_Showcase.unity"]'`. Check `unity command build status`. Follow the local ad hoc signing instructions in docs/architecture/UNITY_6_MIGRATION.md for the generated IAP bundle and app. Builds are local and ignored by Git.


## Night Knit

V cycles through Knit, Original and Both without resetting the pose. Pause with P for still comparisons. With Both selected the original is on the left at the default camera angle. Tab switches to the scale models, using Knit if Both was active. Each finish uses the same FBX and the same mint emission material. The knitted prefab uses object-space yarn shading, so it needs no additional UVs. Use JackKnit.prefab independently or the original Jack.prefab for porcelain.
