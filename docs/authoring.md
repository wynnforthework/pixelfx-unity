# Authoring PixelFX effects

## Project originals

Use a saved variant when the current controls cover the change. To change the drawing or motion for your game, create a project original. Official ports, project originals and saved variants all play through `PixelFxPlayer.Play(asset, context)`.

1. Open **Tools > PixelFX > Effect Library > + New Effect**. Pick a unique ID such as `original/storm-pulse`, a display name, category, canvas dimensions, pivot and duration. Leave room for the largest glow and longest trail.
2. Let Unity compile the basic template and create its default asset. In this example the folder is `Assets/PixelFX/Originals/StormPulse/`. Keep `StormPulseEffect.cs`, `storm-pulse.asset`, helpers and their `.meta` files together. If compilation fails, fix the first Console error and let Unity recompile the existing script.
3. Select the effect under **Originals**. Click **Copy for AI** to capture the ID, source and asset paths, draft values and preview state. Paste the snapshot into Codex with the desired motion, timing and quality differences. For example, ask for a blue pulse that contracts for 0.2 seconds, then expands into six arcs with a spark at each tip in Full. Specify which parameters should be adjustable. Keep edits in this original’s folder.
4. Edit the source in the game project. Use the generated `PixelFxCustomEffect` subclass as the reference for registration, parameters and drawing. Keep the same ID and registration when changing the visuals. A unique ID lets the library resolve the same effect in the editor and in a build. A duplicate must be resolved in the project before testing.
5. Preview at the start, peak and end. Scrub backward with a fixed seed, try Full, Simplified and Off, and confirm the same duration. Save a variant and test both assets after reloading the project. Play the original by ID with `player.Play("original/storm-pulse")` and the saved variant with `player.Play(variant)`.

**Drawing contract.** The basic template draws a single anchored effect. Implement `Render(double time)` using the supplied `Painter`, `Palette`, `Settings` and `Full` flag. Work in local pixels around (0, 0), with +X forward and +Y down. The player clears and composites the painter, applies placement and speed, and schedules quality. Derive motion from the supplied local seconds and seed so seeking and playback agree. Use `Full` for optional particles. Off keeps completion timing without calling the renderer.

**Adjustable controls.** Add a `PixelFxParameter` to the generated class’s `Parameters` array, for example `new PixelFxParameter("arcCount", "Arcs", 6, 3, 12, integer: true)`. Read it inside `Render` with `(int)Settings.GetParameter("arcCount")`. Each entry gives the key, label, default, minimum and maximum. Omit `integer: true` for a continuous slider. Labels and ordering can change. Keep keys stable so variants retain their saved values.

**Registration.** Keep the generated runtime initialization method that calls `PixelFxLibrary.Register<T>()` for your class. The editor discovers concrete subclasses with `TypeCache`, so an effect with a missing startup method can appear in the editor yet fail in a player build. Use a public parameterless constructor and a single class per ID. If your project uses assembly definitions, put the effect in a runtime assembly that references `PixelFx.Runtime`.

**Ownership and portability.** The public library repository ignores `Assets/PixelFX/Originals/`. In your own game repository, back up or version this directory, your variants, any external dependencies and their `.meta` files. Copy them together to a project with a compatible package version. A variant stores settings for an effect ID and needs the definition and its code at runtime. Keep project code out of `Packages/com.pixelfx.unity` and `Library/PackageCache` so updating the package leaves it intact.

### Upgrading a project that used Shuriken

Before switching to v1.0.0, back up the old `Runtime/Effects/original/shuriken/` folder from your installed package, the corresponding `.meta` files, any modified code and the variants in your game. Keep the backup outside the active Unity project. New installations provide 244 official effects. The old hand-authored effect now belongs to the game project.

- Before updating the package, check imported sample scripts for `PixelFxLibrary.Shuriken`. Back up any local edits. Remove that legacy button or replace the old sample with the current catalog-driven sample before opening Unity. The retired constant causes a compile error in older copies, which can prevent the update menu from running.
- If your project already has the migrated original under `Assets/PixelFX/Originals/`, keep it there. Check for a single registration of `original/shuriken`.
- To migrate a legacy package copy, use the new template as a reference for adapting the old drawing code to the public project API. The old script used internal package types. Keep the ID `original/shuriken`, default asset and original GUIDs. With Unity closed, move the backed-up asset and its matching `.meta` together to the project folder after removing the old package copy. Avoid importing two assets with the same GUID. Use `player.Play("original/shuriken")` or the migrated asset for playback.
- Reopen the project and check existing prefab references, saved spin and trail settings, the turn and shorter return trail. If you used an older Demo script, open **Tools > PixelFX > Open Demo** and select **Update Demo Script** when offered.

The remaining sections describe the package’s built-in effects, including internal features for official ports. Use them as visual references when authoring a project original.

## Choose the shape of the effect

- For a color, scale, timing or density adjustment, use a variant. Keep the stable library ID and modify only its draft settings.
- For a one-shot anchored to an actor, use Heavy Cleave. Keep local drawing coordinates in pixels, with +X forward, +Y down, and (0,0) at the documented pivot. The player's sprite places that pivot in Unity world space.
- For a projectile with gameplay-dependent travel, use Fireball Throw. The timeline maps elapsed time to cast, flight and impact. Place effects at the context anchors. Compute flight time from distance and speed, accept zero distance, and accept explicit hit positions and strengths. Keep damage and target selection in gameplay code.
- For a time-sampled effect, derive each particle from the seed and its emission index so seeking does not require running the preceding frames. For stateful simulation, step at 120 Hz and reset and replay on backward seeks.

## Actor-relative effect layers

Choose a layer for each effect stage or visual element. The names describe how it overlaps the bound actor. Anchors set the position independently and can be overridden for a stage or hit.

| Layer | Default anchor | Draw order relative to the actor |
| --- | --- | --- |
| Lower | Feet | Draw the whole element behind the actor. Use for ground marks or shadows. |
| Middle | Body center | Draw the far half behind the actor and the near half in front. For a ring in the standard view, these are the upper and lower arcs of the ring. |
| Upper | Head | Draw the whole element in front of the actor. A foreground impact can use the body or hit anchor and keep this draw order. |

For Middle, split the effect using its authored near/far geometry. A ring uses its own center and plane, so the split follows the ring as it moves. Both passes share the same anchor and playback time. Each stage selects its own actor and may use only the layers it needs.

For an A-to-B cast, put the cast ring in Middle relative to A and play the projectile along its travel path. Put the explosion in Upper relative to B, at B's hit anchor, and follow B throughout the impact phase.

Bind each stage using `PixelFxActorBinding`. The player sorts one order behind or ahead of the actor's `SpriteRenderer` or enclosing `SortingGroup` on the same sorting layer. Reserve one order on either side of the actor. A stage without authored split passes draws entirely in front when bound to Middle.

For Fireball Throw, an explicit `LaunchPoint` sets the projectile's world-space origin. Otherwise, a following cast binding supplies the origin at release. The flight duration is scheduled from the initial distance, and each hit may follow its own actor after the projectile reaches the snapshotted landing point.

### Actor silhouette

Use `PixelFxActorMask` for effects that recolor or outline the actor. Call `Update` with the current `SpriteRenderer` before drawing. Use the `Sprite` overload for preview artwork. `DrawFill` receives each covered pixel's source color, and `DrawOutline` draws one source pixel outward along the four cardinal directions. Both draw into the effect's painter. Pass the sprite pivot in painter coordinates (+Y down) and the painter pixels per actor-local Unity unit to align the overlay.

Use Simple sprite drawing and enable Read/Write on the texture sampled by the sprite, including the atlas texture when packed. Mask coverage is binary and uses nonzero source alpha. Missing sprites, unreadable textures and split-alpha textures return false from `Update`. Skip silhouette passes for an unavailable mask and keep any independent impact art.

## Add or migrate an official definition

Place each effect under `Packages/com.pixelfx.unity/Runtime/Effects/<effect-id>/`. Preserve the full ID path, such as `melee/heavy-cleave` or `moves/fireball-throw`. Keep the effect renderer, particles, effect-specific stage code, and dedicated helpers in that directory. Split a large effect by responsibility with effect-prefixed filenames. Common playback, variants, and the registry live in `Runtime/Core/`. Reusable rasterization and texture code live in `Runtime/Rendering/`. Preserve Unity `.meta` files when moving existing scripts or assets.

Register a unique effect ID, defaults, duration, thumbnail time, canvas bounds, and renderer factory in `Runtime/Core/PixelFxLibrary.cs`. Use existing painter primitives and buffers. Expose only settings that change gameplay readability or appearance. Validate ranges in the timeline and preserve legacy behavior at defaults. Use one shared rendering path for the editor and the runtime.

Include an asset named after the final segment of the effect ID, such as `fireball-throw.asset`, in the effect folder. It can be assigned to the same `PixelFxVariant` field as a user variant. Use a built-in asset as the template, set its name and effect ID, and give the new asset its own Unity GUID. The built-in asset resolves its settings from the C# registry through `useLibraryDefaults`. Saved variants keep a snapshot of their settings.

Full quality may add sparks, smoke and debris. Simplified retains the key shape, travel cues and hit flash. Off schedules timing only. Quality switches must not change duration or completion. Use stable seeds and avoid per-frame allocations in an effect's steady state.

## Verify

Compile in Unity 2022.3, preview at several times and check that seeking back returns the same frame. Check first and last frames, silhouettes, pivot, tight bounds, palette variation and the simplified look. For a migration, compare representative captures with upstream at the same scale, seed and time. Document adaptations and count a port as verified when gameplay and visual checks pass. For phased effects, also exercise short, long and zero-distance casts, different strengths and stop behavior.

Retain upstream copyright and MIT credits. Use the pinned upstream commit in the migration checklist. Document approximate adaptations there and count only upstream effect IDs. Project originals have their own validation records in the game project.
