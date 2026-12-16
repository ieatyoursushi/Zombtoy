---
name: zombtoy-unity
description: Use for Zombtoy Unity 6 Editor work, gameplay checks, or Blender asset imports. Skip backend-only changes.
---

# Zombtoy Unity

Check git worktree list, git status and ProjectSettings/ProjectVersion.txt. Resolve the requested checkout before editing. The Desktop copy may still be on 2022. Keep each Library independent.

From the chosen checkout root, run `unity command --project-path "$PWD" editor status`. Verify the path and idle state before editing. If closed, launch with `bash DevTools/shell_scripts/open-unity.sh`. Use the unity-pipeline skill and installed package Documentation~ for live commands. Preserve unsaved scenes. Start full gameplay checks from Assets/Menu.unity.

For offline validation with this Editor closed, run `bash DevTools/shell_scripts/validate-unity.sh assets` or use build for a Mac smoke player. Read docs/architecture/UNITY_VALIDATION.md for state backups and docs/architecture/UNITY_6_MIGRATION.md for baseline warnings and local score persistence. Distinguish scripted tests from physical inputs and listening checks.

For original models use Blender background mode with --factory-startup --python-exit-code 1 and a reviewed Python script. Keep source and trial exports outside Assets. Inspect FBX scale, pivot, rig, materials and Built-in shader compatibility before prefab integration. Keep existing GUIDs when updating assets. Record third-party sources and licenses.

Review the diff for importer churn and report the exact checkout, verification results and untested behavior.
