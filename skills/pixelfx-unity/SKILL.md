---
name: pixelfx-unity
description: Tune PixelFX for Unity variants, create project originals in Assets with C# and Copy for AI, or maintain official JavaScript ports in the Unity package.
---

# PixelFX for Unity

Read [the project authoring guide](../../docs/authoring.md) before editing an effect. It defines the coordinates, time, quality levels and acceptance checks.

Start with the selected ID, script and asset paths, draft settings and preview state from **Copy for AI** when available. Check them against the current project. Use the following routes.

1. **Tune a variant.** Use existing controls for palette, speed, density or placement. Preview the draft, choose **Save As Variant** in the game project or explicitly update the named user asset. Preserve the definition and other variants.
2. **Create or change a project original.** Use **+ New Effect** in the Effect Library for a new ID. For an existing original, open the generated C# file in `Assets/PixelFX/Originals/`. Follow the [project authoring workflow](../../docs/authoring.md#project-originals). Change code first, then generate the preview in Unity. Keep the registration, stable ID, parameter keys and asset GUIDs. Use an official effect as a visual reference when requested. Keep project code out of the package, including its registry, and never edit `Library/PackageCache`. Do not add a project original to the upstream checklist.
3. **Maintain an official effect.** Work in the package repository only for an explicit library fix or upstream port. Find the implementation under `Packages/com.pixelfx.unity/Runtime/Effects/<effect-id>/` and the registry in `Runtime/Core/PixelFxLibrary.cs`. For migrations, start at **Resume here** in [the migration checklist](../../docs/migration.md). Check the working tree and update the queue before editing. Use the pinned revision, inspect dependencies, preserve seed, anchor and timing, and retain source attribution. Record a resumable checkpoint or update the completed entry after a seeded comparison.

Preview and runtime must use the same effect implementation. Verify scrubbing and Full, Simplified and Off at their intended timing. For originals, verify discovery after recompilation and play a saved variant. Report what ran and what remains unverified.

## Commit each verified step

- Inspect `git status --short` and the existing staged and unstaged diffs at the start.
- Respect the owning project's source-control policy. This public repository ignores project originals. Never force-add them or their previews. In a separate game repository, keep the project’s scripts, assets and corresponding `.meta` files together under its own backup or version control.
- Commit each completed, verified step locally before starting the next one. Give each commit one purpose, such as an effect port, a standalone refactor, or a docs change. Include the code, Unity assets and `.meta` files, and any sample or documentation updates needed for that purpose.
- Stage only the relevant paths or hunks. Review `git diff --cached` and `git diff --cached --check` before committing. Preserve other work already in the tree or index.
- For an effect port, include its verification evidence, catalog status, README totals and next queue item in the same commit. For unfinished work, record the remaining work and verification status in the migration checklist.
