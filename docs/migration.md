# Upstream migration checklist

Pinned upstream revision [patch-gg/pixelfx@5294518](https://github.com/patch-gg/pixelfx/tree/5294518ce7c72e48b6100a744596e0acf57f2826). This file is the source of truth for the 244 effect IDs and the migration queue.

## Resume here

| Effect or dependency | Status | Next action |
| --- | --- | --- |
| `lightning/lightning-strike` | Pending | Port Lightning Strike at seed 5 and 30 FPS on 240 × 264 with ground pivot (120, 228). Compare the 3 s sequence, charging sigil, stepped leader, strikes at 0.76, 1.04 and 1.26 s, cooling channels, cracks and scorch. Verify both Middle passes, reverse seeks, both palettes and all qualities. |

1. Read this queue and run `git status --short` at the Unity project root. Check the effect folder and existing diffs before resuming an in-progress entry.
2. Use a checkout of the pinned upstream revision. The source for each ID is `src/fx/<effect-id>.js`. Follow the [authoring guide](authoring.md) and [repository skill](../skills/pixelfx-unity/SKILL.md). Record the effect's layering requirements in the active queue entry before coding.
3. Set the queue status to **In progress** before starting. After implementation, record any unfinished step, dependency, or validation failure directly in the queue before stopping.
4. Run `PixelFx.Editor.PixelFxValidation.Run` in Unity 2022.3 and compare representative Full frames against the pinned JavaScript source at the same seed and 30 FPS. Check anchor, duration, the library preview, asset playback, and the Simplified and Off quality levels.
5. Check a catalog entry when it passes. Store the seed, comparison frames and any intentional differences in the completed entry or a linked evidence file. Update both README totals to match the checked entries. The original Shuriken belongs outside the upstream count.
6. Follow [the commit rules](../skills/pixelfx-unity/SKILL.md#commit-each-verified-step). Commit the verified port, its evidence and the updated queue together before starting the next effect. Review the staged diff and check `git status --short` after committing.

An unchecked entry without a queue note is pending. Keep upcoming batches small enough to leave a verified checkpoint between them.

## Character layering assessment

For each next effect, read its upstream drawing passes and any referenced effects or helpers. Check `drawBack`, `draw`, `p.layer`, per-particle layer arguments, and far/near geometry. A `drawBack` declaration is a search lead. Inspect what it draws and what should sit between the passes. Check actor mask or pixel reads separately. For chained actions, inspect the cast, travel and hit phases and any upstream `act` events.

Use the [Lower, Middle and Upper authoring convention](authoring.md#actor-relative-effect-layers). For each stage, record the layer choices, anchor, sorting reference, and whether it follows an actor or uses a position snapshot. Record any required actor mask or action events. When a prerequisite is missing, put it in the queue, verify and commit the shared capability first, then verify and commit the effect. Layered acceptance includes testing overlap with a character and comparing the standalone preview with upstream.

| Effect | Layering and actor requirements |
| --- | --- |
| `impacts/ground-slam` | Use a foot anchor. Crater, cracks, embers and back particles are Lower. The dust ring is Middle with far and near passes. Shock fronts, rocks, foreground particles and the flash are Upper at the foot anchor. Verify the upstream order with an actor between the passes. |
| `explosions/small-explosion` | Use a foot anchor. For Middle, smoke, dust, scorch, ground blazes and the far shock front are behind the bound renderer. The near shock front, rocks, hot particles and flash are in front. Placement follows the binding's follow or snapshot setting. Fireball Throw will use the combined art for each Upper impact. |
| `arcane/magic-circle-cast` | Anchor at the feet. Middle draws the far floor geometry, far runes and light column behind the actor. Near floor geometry, near runes, pen glints, particles and the flash draw in front. Use the bound renderer or sorting group and honor follow or snapshot placement. |
| `fire/fire-ring` | Anchor at the feet. Middle draws scorch, the far arc, far flames and smoke behind the bound renderer or sorting group. The near arc, near flames and burst flash draw in front. Flame puffs and embers stay on their source side. The binding controls follow or snapshot placement. Gameplay owns poses, hit stop, shake, impact dust and target charring. |
| `holy/divine-shield` | Anchor at the feet and honor the binding's follow or snapshot placement. Middle puts the far film, far lattice, far seal and glow behind the bound renderer or sorting group. The near film, near lattice, rim, glints, motes, near seal and optional sprite-mask outline draw in front. The game owns the defensive pose. |
| `holy/blessing` | Anchor at the feet and honor follow or snapshot placement. Middle draws the cone, rays and pool glow behind the bound renderer or sorting group. It draws the floor highlight, falling sparkles, motes and optional top-facing sprite highlights in front. Falling sparkles use projected sprite coverage for contact. Gameplay owns the blessing pose. |
| `holy/halo` | Use the foot pivot with the ring 46 pixels above it. Use Upper for foreground sorting against the bound renderer or sorting group and honor follow or snapshot placement. Both arcs, their accent lights, dust and projected head lighting share one pass. Gameplay owns the prayer pose. |
| `holy/heal` | Anchor at the feet and honor follow or snapshot placement. Middle draws the warm pool, far petals, far hoop and rear spiral trails behind the bound renderer or sorting group. Near petals, near hoop, sprite recolor, front spiral trails, edge sparkles, heart pops and the final flash draw in front. Gameplay owns the healing pose. |
| `holy/heal-aoe` | Use a world ground point or a bound actor's foot anchor. Middle draws the ground wash, far crest, far plus signs and their particles behind the sorting reference. The seed, release flash and jet, near crest, near plus signs and foreground particles draw in front. Honor follow or snapshot placement. The effect needs no actor pixels and healing remains gameplay-owned. |
| `holy/holy-pillar` | Use a world ground point or a bound actor's foot anchor. Middle draws the shaft fan, far sigil and rear particles behind the sorting reference. The sun, near sigil, timed flashes, lit dust and foreground particles draw in front. Honor follow or snapshot placement. |
| `holy/smite` | Use a world ground point or a bound actor's foot anchor. Middle draws cracks, crater, smoke and the far ground wave behind the sorting reference. The mark, falling bolt, afterimage, near ground wave, air shock, chips and impact flash draw in front. Honor follow or snapshot placement. |
| `holy/sunburst` | Use a world point or a bound actor's center. The core, rays and glints form one pass without sprite sampling. Middle and Upper draw in front of the sorting reference and Lower draws behind it. Honor follow or snapshot placement. |
| `holy/feather-burst` | Use a world point or a bound actor's center. Middle draws small feathers and the puff behind the sorting reference, with the central flash, air ring, large feathers, flakes and glints in front. Honor follow or snapshot placement. No sprite mask is needed. |
| `holy/resurrection` | Use a world position or the actor's foot anchor. Middle draws the shaft, far ground ring, wings and rear loose feathers behind the actor. Near ground light, body recolor and rim, halo and foreground feathers and particles draw in front. Follow or snapshot placement is caller-controlled. Gameplay owns the rise and landing poses and dust cue. |
| `fire/flame-pillar` | Use a fixed ground position, or snapshot the actor's foot anchor with `follow: false`. Middle draws cracks, smoke, dust and the far shock ring behind the actor. The main column, debris, fire puffs, near shock ring and eruption flash go in front. The upstream effect has no actor mask or pose dependency. |
| `fire/fire-tornado` | Use a ground anchor. For Middle sorting, put smoke, floor light, far embers and far foot-ring flames behind the actor. Put the funnel, shed flame, near ring and near embers in front. The upstream draw order provides the geometric split and has no actor mask dependency. |
| `fire/fire-breath` | Use the mouth as the emission anchor and the supplied direction as the jet axis. The source draws smoke behind the flame within the effect, with no actor-relative depth split. Use a single foreground pass with an explicit mouth anchor. |
| `fire/flamethrower` | Use an explicit nozzle anchor and the supplied direction. Draw the jet, pilot and particles in one foreground pass. The smoke precedes the jet in the source's internal draw order. |
| `fire/campfire` | Use a stationary ground anchor for the prop. Preserve the internal ordering of smoke, logs, coals and flames. The source has no actor-relative split or mask dependency. |
| `fire/brazier` | Use a stationary ground anchor. Preserve the internal order of floor light, stand, rear rim, fire, coals, front bowl and sparks on one surface. The source has no actor-relative split. |
| `fire/candle` | Use a stationary ground anchor for the dish. Preserve the candle and flame's internal drawing order on one surface. The source has no actor-relative split. |
| `fire/torch` | Use the retaining ring as the wall anchor. For background sorting, supply an explicit wall anchor with Lower and `follow: false`. The plate, handle, ring, fire, wrap and particles share one upright surface. No actor mask or action events are needed. |
| `fire/spirit-flame` | Use a stationary world point at the base of the floating flame. The bob, wisps, strands, light and sparks share one upright surface. The source has no actor-relative split, mask or pose dependency. |
| `fire/meteor` | Use a fixed ground impact point or snapshot the foot anchor with `follow: false`. Middle puts the crater, back particles, ground blazes and far shock wave behind the sorting reference. Draw the near wave, rocks, incoming meteor and trail, cooling core, front particles, flash and rays in front. No actor mask or pose events are required. |
| `explosions/big-explosion` | Use the ground pivot (180, 262) with a world point or a foot anchor snapshot (`follow: false`). Middle draws the scorch, far shock wave, back particles, column, plume and blazes behind the sorting reference. Draw the near wave, dome, debris trails, rocks, front particles, flashes and floor light in front. No mask or pose events are needed. |
| `explosions/barrel-explosion` | Use a ground point or a foot snapshot (`follow: false`) at pivot (150, 204). Middle keeps the slick, scorch, far wave, smoke, dust and ground fires behind the sorting reference. The shaking drum, near wave, front particles, staves, lid, flash and lights draw in front. No actor mask or pose events are required. |
| `explosions/dirt-explosion` | Use ground pivot (130, 206) or a foot snapshot (`follow: false`). Middle draws the crater, far wave, smoke and dust behind the sorting reference. The near wave, flash dome, clods, grit streaks and floor light draw in front. No actor mask or pose events are required. |
| `explosions/grenade` | Use a world ground point or a foot snapshot (`follow: false`) at pivot (160, 170). Middle draws the scorch, far wave and rear particles behind the sorting reference. The grenade and fuse, near wave, shrapnel, front particles, flash, light ring and floor glow draw in front. Keep the authored trajectory and blast offsets. No mask or pose events are required. |
| `explosions/smoke-bomb` | Use a ground point or foot snapshot (`follow: false`) at pivot (130, 156). Middle draws rear particles and smoke lobes with depth below −0.35 behind the sorting reference. Draw the canister and fuse, remaining smoke lobes, front particles, flash and lights in front. Preserve depth ordering within each pass. No actor mask or pose events are required. |
| `explosions/implosion` | Use a fixed world center or a body-center snapshot. The source draws the void, contracting rings, grit, core, release and particles in one pass. Keep them together in front of the sorting reference for Middle or Upper. No mask, pose or separate rear pass is required. |
| `explosions/plasma-explosion` | Use a fixed world center or body-center snapshot. For Middle, draw the far half of the tilted ring behind the sorting reference. Draw the shell, flash, shock rings and arcs in front, then the near half of the tilted ring, particles and lights. Split on the ring’s own center at local y = 4. No mask or pose events are required. |
| `explosions/firework-burst` | Anchor at a fixed burst center or body-center snapshot. Use the source’s back pass for the ascent and burst vapour. The rising shell, trails, star heads, sparkle flashes, front particles and lights draw in front of the Middle sorting reference. No mask, pose or follow behavior is required. |
| `explosions/firework-rocket` | Use a fixed world launch point or foot snapshot. Keep the ascent and detonation offset in local space. For Middle, draw the launch, ascent and burst vapour behind the sorting reference. Draw the rocket, fronds, trails, crackles, sparks and lights in front. No actor mask or pose events are required. |
| `explosions/cartoon-pow` | Use a fixed impact point or body-center snapshot. The source draws the burst, lettering, sparks and stars in one pass. Keep the artwork together in front of the actor for Middle or Upper. No rear pass, mask or pose events are required. |
| `explosions/nuke` | Use a fixed ground point or foot snapshot. For Middle, keep the far ground shock, rear particles, condensation skirt, cap, column and floor light behind the sorting reference. Put the white flash, near ground shock, fireball, front particles, airborne shock and wash in front. No mask or pose events are needed. |
| `ice/frost-nova` | Use a ground snapshot at the caster’s feet. For Middle, place frost, the far ring, rear crystals and back particles behind the caster. Place the near ring and crystals, snowflake, flash, light, shards and front particles in front. No mask is needed for the bare artwork. Upstream act includes caster poses and dust at 0.42 s, target ice at 0.66 s and thaw at 2.9 s. Keep these actor cues distinct from effect rendering. |
| `ice/ice-spikes` | Anchor the directional wave at a fixed ground point or foot snapshot. For Middle, keep frost and rear vapour behind the actor. Draw the clusters, cold light, glints, broken panes, shards and foreground particles in front. The back blades sort within each cluster in the foreground pass. No actor mask or pose events are required. |
| `ice/ice-shatter` | Use a fixed ground point or foot snapshot. For Middle, keep the floor and rear ice dust behind the actor. Put the block, cracks, impact flare, cold light, rolling panes, fragments and front particles in front. The source draws the block itself without a character mask or pose events. |
| `ice/ice-crystal` | Use an upright ground point or foot snapshot. For Middle, draw the floor shadow, pool of light and far orbiting motes behind the actor. Draw the crystal, cold glow, facet highlights and near motes in front. Keep the bobbing offset local to the effect. No actor mask or pose events are needed. |
| `ice/snowflake-burst` | Use an upright ground point or foot snapshot. The burst center is 48 px above it. Keep the gathering, flash, ring, spinning flakes, melting streaks, particles and lights together in Upper above the bound renderer or sorting group. Upstream uses one draw pass without a mask or pose events. Check `flakeDesign`, `snowflake` and `endBy` in `ice/_lib.js` and the core particle, flare, sparkle and light helpers. |
| `ice/icicle-fall` | Keep the ground point fixed and upright. For Middle, put the shadow, floor frost, far half of the impact ring and rear particles behind the bound renderer or sorting group. Put the hanging frost, icicle, near ring, flash, panes, splinters, front particles and lights in front. Check `Panes`, `splitPoly`, `centroid` and `endBy` in `ice/_lib.js` and the core `Bits` and particle helpers. No actor mask or pose events are needed. |
| `ice/ice-lance` | Use the caller’s projectile position and direction. With an actor, sort the single Upper pass above its renderer or sorting group and use an explicit projectile anchor for follow or snapshot placement. Both arcs of the cold rings are internal to the projectile. Check `blade` in `ice/_lib.js` and core `cycle` and `fly`. No actor mask or pose events. Keep `moves/ice-lance-throw` separate. |
| `ice/frost-breath` | Bind the mouth transform and sort relative to the caster. Honor follow or snapshot placement and the supplied breath direction. For Middle, keep the gust and large slow billows behind the actor. Draw cone lighting, brighter puffs, snow, streaks, tumbling crystals and the mouth flare in front. Check `cycle`, `fly`, `flyV`, `loopNoise` and `tileFbm`, including puffs that outlive one period. No actor mask or pose events are required. |
| `ice/blizzard-vortex` | Anchor at the feet and sort around the bound renderer or sorting group, honoring follow or snapshot placement. For Middle, put the drift, ground glow, far foot spray, streaks and orbiters behind the actor. Put the funnel body, throat light, near streaks, orbiters, foot spray and top cloud in front. Check `cycle`, `axis`, `radius`, `foot`, `streaks`, `orbiters` and `body`. No mask or pose events are required. |
| `ice/freeze` | Bind at the feet and sort relative to the actor. For Middle, put floor frost and rear dust behind the actor. Draw the frozen silhouette, block, light, panes, shards and foreground particles in front. Upstream uses actor 2, its mask and pixel colors to propagate ice from the feet at 0.14–0.62 s. Check projection, sprite changes and seeded replay. Keep independent ice art visible if the mask is unavailable. Check seal at 0.6 s, cracks at 2.2 and 2.34 s, burst at 2.52 s and thaw. Keep pose changes, hit stops and camera shake at 0.62 and 2.52 s separate from rendering. |
| `impacts/bullet-impact` | Anchor at the base of the wall. The impact is at (0, −height), with the wall on the right. Use Middle with the bound renderer or sorting group, honoring follow or snapshot placement. Only the back particles in `drawBack` sit behind the reference. Keep the cooling cracks, pock mark, half-ring, front particles, star and lights together in `draw`. Inspect `stone`, `spikes`, `star` and `SOOT` in `impacts/_lib.js`. No actor mask or pose events. |
| `impacts/heavy-landing` | Sort relative to the landing actor at the feet. Use Middle with the dent, cracks, far ring halves and rear particles behind the actor. Draw the near ring halves, front dust, bouncing rocks, contact streak and glow in front. Check `stone`, `makeCracks`, `drawCracks`, `dustRing`, `rockShape`, `rock` and the secondary dust on landing. Honor follow or snapshot placement. No mask is needed. Gameplay owns the landing pose, hit stop and shake at 0.005 s. |
| `impacts/impact-frame` | Upstream uses one `draw` pass and no actor mask, pose or `drawBack`. Use a centered, upright foreground overlay (Upper sorting, explicit center anchor) with the burst aimed at the supplied point. Check the opaque first four frames and the transparent spaces between receding lines. Keep camera framing under caller control. |
| `impacts/ricochet` | Use a foot or explicit ground anchor with the bound renderer or sorting group and honor follow or snapshot placement. For Middle, draw the cooling skid, its glow and rear particles behind the reference. Keep front particles, incoming and outgoing tracer, star, half-ring, contact flash and lights in front. Check `stone`, `spikes`, `star` and `SOOT` in `impacts/_lib.js`. No mask or pose events. |
| `impacts/shield-block` | Bind to the feet and sort against the renderer or sorting group, honoring follow or snapshot placement. Use Middle for the far and near halves of the dome. Draw the floor contact, star, sparks, motes and glow in front. Check `dome`, `onDome`, `star`, `spikes`, the separate spark palette and the cell fade starting at 0.5 s. No actor mask is required. Gameplay owns the brace pose, hit stop and shake at 0.005 s and foot dust at 0.01 s. |
| `lightning/ball-lightning` | Use a single upright Upper pass at the ground anchor or explicit origin. Sort in front of the bound actor and honor foot follow or snapshot placement. Upstream has one `draw` pass and no actor, mask, pose or rear layer. Keep the floor glow and bolt in the same pass as the orb. Check `VOLT`, `PLASMA`, `zigzag`, `stroke`, `crackle`, `flight`, `spark` and `cycle`. |
| `lightning/chain-lightning` | Bind to the caster’s feet or an explicit origin and sort against its renderer or sorting group. Honor follow or snapshot placement for the whole authored chain. In Middle, keep ground scorches and rear particles behind the actors. Draw the hand, links, nodes, contact flashes, ground arcs, front particles and lights in front. Preserve hand (10, −16) and targets (58, −22), (104, −30), (150, −19) for comparison. Check `bowed`, `stroke` with partial paths, `crackle`, `trace`, `scorch`, seeded streams, particles and lights. No mask. Gameplay owns the poses, shock reactions, hit stop, push and shake. |
| `lightning/charge-up` | Use the caster’s feet or explicit origin and sort against the renderer or sorting group. Honor follow or snapshot placement. Middle puts floor glow and back particles behind the caster. Draw the charging core at (15, −21), arcs, release, front particles and lights in front. Check `edgeOf` and `p.mask` against the projected actor mask, including the 0.07 s release flash. Verify the stock actor, a custom readable sprite and fallback without a mask. Gameplay owns poses, hit stop, shake and foot dust. |
| `lightning/electrified` | Bind to the actor’s feet or explicit origin and sort against its renderer or sorting group. Verify follow and snapshot placement. Middle puts the outer outline and ground glow behind the actor. Draw the silhouette recolor, edge arcs, grounding bolts and sparks in front. Check `edgeOf`, `luma`, `crackle`, `cycle`, `flight` and `spark`. Both passes need the projected mask. Review `PixelFxSurface` back-pass refresh, including sprite swaps and missing or unreadable sprites. Verify actor 2 and custom art. Gameplay owns the jolt poses. |
| `lightning/lightning-strike` | Use an upright ground or foot anchor and the bound renderer or sorting group. Verify follow and snapshot placement. In Middle, draw the dark veil, rear half of the sigil, cracks, scorch and rear particles behind the actor. Keep the near half, leader, strokes, impact flash, front particles and lights in front. Inspect `sigil`, `bend`, `stroke`, `crackle`, `trace`, `scorch` and `heat`. No actor mask or pose events. |
| `moves/fireball-throw` | For the requested A-to-B acceptance case, the Middle cast ring follows A and the projectile follows its travel path. Each Upper impact follows its own target at its hit anchor for the full impact phase. Check with A and B moving and using different sorting orders. This is a Unity acceptance case for stage-specific binding and sorting. |
| `impacts/hit-flash` | Draw the recolor, outline and hit accents in front of the hit actor. Use the sprite pivot for the mask and the chest for the hit accents. Follow the renderer and its current sprite throughout the effect. The game owns the hit pose, hit stop and camera shake. |
| `melee/heavy-cleave` | Standalone frames are verified. Upstream places the far and near shock-ring halves around the fighter. Revisit actor-overlap playback once shared layering is available. |

## Latest checkpoint

**63 / 244 verified** (25.8%) in Unity. All 11 impact effects, 10 ice effects and 12 explosion effects are verified. Electrified passed the seeded loop comparison and both Middle sprite refresh checks. Interactive Play Mode checks for Electrified, Charge Up, Chain Lightning, Ball Lightning, Shield Block, Ricochet, Impact Frame, Heavy Landing, Bullet Impact, Freeze, Blizzard Vortex, Frost Breath, Ice Lance, Icicle Fall, Snowflake Burst, Ice Crystal, Ice Shatter, Ice Spikes, Frost Nova, Nuke, Cartoon POW, Firework Rocket, Firework Burst, Plasma Explosion, Implosion, Smoke Bomb, Grenade, Dirt Explosion, Barrel Explosion, Big Explosion, Meteor, Spirit Flame, Torch, Candle, Brazier, Campfire, Flamethrower, Fire Breath, Fire Tornado, Flame Pillar, Resurrection, Feather Burst, Sunburst, Smite, Holy Pillar, Healing Ring, Heal, Halo, Blessing, Divine Shield, Fire Ring, Magic Circle Cast, Small Explosion, Ground Slam and Hit Flash remain open.

Shared actor masks passed `PixelFx.Editor.PixelFxValidation.Run` in Unity 2022.3.62f3. The check covers source RGB and nonzero alpha, a four-neighbor outline, sprite-frame changes on the same sheet, both flips around an off-center pivot, conversion from sprite PPU to painter PPU, and clearing an unavailable mask. The sprites in the check use a readable, unsplit sheet.

Unity 2022.3.62f3 batch validation passed for Lower anchor snapshots, Middle passes on opposite sides of a caster's sorting group, launch from a moving caster, Upper impacts following separate targets, and stop cleanup. Full, Simplified and Off keep the same duration, and Off creates no sprite surfaces. The imported **Layered Fireball** Demo compiled. Rendered sample frames show both sides of the cast ring around the moving caster and the blast in front of the moving target. [Sample keyframes](media/fireball-throw-layered.png)

### Fireball Throw comparison

Captured 205 frames per build at seed 1 and 30 FPS through the 6.81-second reference timeline. The [comparison sheet](media/fireball-throw-comparison.png) shows upstream JavaScript, Unity Full and Unity Simplified at frames 15, 34, 46 and 90. The captures isolate the effect art on a 356 × 244 canvas with origin (64, 198). The Unity capture supplies anchors to match the source's charge (15, -22), launch (28, -22), flight endpoint (184.4, -22) and impact (190, 0), at 32 pixels per world unit. Both builds use child seeds 1, 2 and 3 and the upstream default stage palettes. Twelve Full frames match exactly in RGBA. At an alpha threshold of 32, mean silhouette overlap (intersection over union) is 73% for cast, 93% for flight and 90% for impact, excluding frames where both silhouettes are empty. Stage-local sampling, movement at the reference subpixel positions and the different canvas edge falloff affect the byte comparison.

| Stage | Unity playback |
| --- | --- |
| Cast | Spell Charge is centered on the supplied cast anchor. The upstream 0.08-second cue appears on the first available 30 FPS sample. Short casts can reduce the lead-in. Middle splits the tilted rings at the orb's horizontal plane. The orb and charge accents draw in front. |
| Flight | Fireball follows the launch-to-landing path and rotates with travel direction. The caller's distance and speed determine flight duration. |
| Impact | Each hit plays Small Explosion at its own anchor with radius, firelight and particle counts driven by impact strength and blast size. Upper draws the combined art in front. Gameplay owns the original actor poses, hit stop, shake, throw dust and actor charring. |

Full and Simplified reproduced all 205 captured frames after a forward and backward seek. Duration and cleanup, near/far and zero-distance timing, caster and target movement, and primary versus secondary impacts passed batch validation. All 246 standalone Full PNGs for the three reused effects matched their pre-integration captures.

| Effect | Verification | Evidence |
| --- | --- | --- |
| `fire/spirit-flame` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 7 and 30 FPS on an 80 × 124 canvas with pivot (40, 94), all 90 Full frames matched upstream alpha. RGB differed by at most one 8-bit level per channel. Full and Simplified reproduced every frame on backward seek and matched the first frame at three seconds. Simplified keeps the hollow core, bright rim, side wisps, rising strands and glow while skipping detached curls and sparks. Batch checks covered a fixed anchor, upright placement, Middle foreground sorting, preview and runtime agreement, seed, palette, glow, manual stop and cleanup. Each quality completes one cycle at default speed. Off creates no surfaces. All 1,560 regression frames from nine existing fire effects matched pixel for pixel. Interactive Play Mode review remains open in the Spirit Flame Demo. | [Comparison](media/spirit-flame-comparison.png) · [Animation](media/spirit-flame.gif) |
| `fire/meteor` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset playback and Demo compilation passed. At seed 9 and 30 FPS, all 150 Full frames matched upstream alpha on the 272 × 232 canvas with pivot (150, 208). RGB differed by at most one 8-bit level except for three red samples on frame 40 that differed by two. The 120 Hz simulation crosses the 0.62 s impact threshold on step 75. Full and Simplified reproduced every frame on backward seeks and cleared at five seconds. Simplified keeps the falling rock, flame blades, crater, wave, flash and cooling core while skipping particle and debris simulation. Batch checks covered the stationary foot snapshot, upright flight, Middle sorting, preview and runtime pixels on both passes at 0.75 s, seed, palette, glow, stop and cleanup. All qualities finish at five seconds. Off creates no surfaces. All 2,064 regression frames from Small Explosion and ten fire effects matched their previous captures. Interactive Play Mode review of the Meteor Demo remains open. | [Comparison](media/meteor-comparison.png) · [Actor layers](media/meteor-layers.png) · [Animation](media/meteor.gif) |
| `fire/torch` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 4 and 30 FPS, all 60 Full frames matched upstream alpha on the 72 × 120 canvas with wall pivot (36, 94). Ten RGB channel samples differed by two 8-bit levels and the rest by at most one. Full and Simplified reproduced all frames after backward seeks and matched the first frame at the two-second boundary. Simplified keeps the bracket, wood, glowing wrap, five flame tongues and wall light, skipping smoke, detached flames and embers. All qualities finish one cycle at default speed. Off creates no surfaces. Batch checks covered a fixed wall point, upright orientation, background sorting, manual stop, cleanup, palette, seed and glow changes. All 1,440 Full and Simplified regression frames of eight earlier fire effects matched pixel for pixel. Interactive Play Mode review remains open in the Torch Demo. | [Comparison](media/torch-comparison.png) · [Animation](media/torch.gif) |
| `fire/candle` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed after correcting the script asset GUID. At seed 2 and 30 FPS, all 120 Full frames matched upstream alpha on the 56 × 76 canvas with ground pivot (28, 64). RGB differed by at most one 8-bit level. Full and Simplified reproduced all frames after backward seeks and matched at the four-second loop boundary. Simplified keeps the brass dish, moving wax bead, blue flame root and light while skipping smoke and motes. Playback verified a stationary ground anchor, upright orientation, sort order, manual stop and cleanup. All three qualities complete one cycle at default speed. Off creates no surfaces. The seven existing fire effects matched all 1,200 Full and Simplified regression frames pixel for pixel. Interactive Play Mode review remains open in the Candle Demo. | [Comparison](media/candle-comparison.png) · [Animation](media/candle.gif) |
| `fire/brazier` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 8 and 30 FPS, all 90 Full frames matched upstream alpha on the 112 × 148 canvas with ground pivot (56, 136). RGB differed by at most one 8-bit level. Full and Simplified reproduced every frame after backward seeks and matched at the three-second loop boundary. Simplified keeps the iron stand, bowl, coals, flame tongues and warm light. Batch playback verified stationary ground placement, upright orientation, a single surface at the requested sort order, manual stop and cleanup. All three quality levels complete one cycle at default speed. Off creates no surfaces. All 1,020 Full and Simplified regression frames of six existing fire effects remained pixel-identical. Interactive Play Mode review remains open in the Brazier Demo. | [Comparison](media/brazier-comparison.png) · [Animation](media/brazier.gif) |
| `fire/campfire` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 3 and 30 FPS, all 90 Full frames matched upstream alpha on the 128 × 128 canvas with ground pivot (64, 112). RGB differed by at most one 8-bit level. Full and Simplified reproduced every frame after backward seeks and matched at the three-second loop boundary. Simplified keeps crossed logs, coals, flame tongues and floor light. Batch playback verified a fixed ground anchor, upright placement, manual stop and cleanup. All three quality levels complete one cycle at default speed. Off creates no surfaces. All 840 Full and Simplified regression frames from five existing fire effects stayed pixel-identical. Interactive Play Mode review remains open in the Campfire Demo. | [Comparison](media/campfire-comparison.png) · [Animation](media/campfire.gif) |
| `fire/flamethrower` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 3 and 30 FPS, all 48 Full frames matched upstream alpha on the 184 × 104 canvas with pivot (30, 60). RGB differed by at most one 8-bit level. Full and Simplified reproduced every frame after backward seeks and matched at the 1.6-second loop boundary. Simplified retains the stream, pilot flame, travelling gaps and glow while omitting decorative particles. Runtime checks covered foreground sorting, following emission anchor, diagonal and left-facing rotation, standalone placement, manual stop and cleanup. All three quality levels complete one cycle at default speed. Off creates no surfaces. The 744 Full and Simplified regression frames of Fire Ring, Flame Pillar, Fire Tornado and Fire Breath matched pixel for pixel. Interactive Play Mode review remains open in the Flamethrower Demo. | [Comparison](media/flamethrower-comparison.png) · [Animation](media/flamethrower.gif) |
| `fire/fire-breath` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 6 and 30 FPS, all 45 Full frames matched upstream alpha on the 160 × 116 canvas with mouth pivot (12, 72). RGB differed by at most one 8-bit level. Full and Simplified reproduced each frame after backward seeks and matched at the 1.5-second loop boundary. Simplified retains the flame cone, edge tongues, jet core and glow. Runtime checks covered foreground sorting, a mouth anchor following its actor, diagonal and left-facing aim, a standalone world anchor and manual stop. All three quality levels complete one cycle at default speed. Off creates no surfaces. Fire Ring, Flame Pillar and Fire Tornado matched all 654 Full and Simplified regression frames pixel for pixel. Interactive Play Mode review remains open in the Fire Breath Demo. | [Comparison](media/fire-breath-comparison.png) · [Animation](media/fire-breath.gif) |
| `fire/fire-tornado` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 4 and 30 FPS, all 60 Full frames matched upstream alpha on the 120 × 152 canvas with foot pivot (60, 136). RGB differed by at most one 8-bit level. Full and Simplified reproduced every frame on backward seeks and matched at the two-second loop boundary in combined, back and front passes. Simplified retains the rotating funnel, split foot flames and glow while skipping the orbiting embers, smoke and shed fire. Batch playback verified Middle sorting and a fixed anchor after the actor moved. Each playback completes after one two-second cycle at default speed. Off creates no surfaces. Fire Ring and Flame Pillar stayed pixel-identical across 534 Full and Simplified regression frames. Interactive Play Mode review remains open in the Fire Tornado Demo. | [Comparison](media/fire-tornado-comparison.png) · [Animation](media/fire-tornado.gif) · [Layer composite](media/fire-tornado-layers.png) |
| `fire/flame-pillar` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. With seed 5 at 30 FPS and a fixed 120 Hz simulation step, all 150 Full frames matched upstream alpha on a 184 × 256 canvas with foot pivot (92, 232). RGB differed by at most one 8-bit level except for one channel sample that differed by two. Full and Simplified reproduced each frame after seeking backward. Simplified keeps cracks, fire column, split shock ring and eruption flash and skips simulated particles and debris. Runtime checks covered Middle sorting, the fixed ground anchor after the actor moved, and five-second completion and cleanup in all three qualities. Off creates no surfaces. All 234 Fire Ring Full and Simplified regression frames matched pixel for pixel after extracting the shared fire drawing. Interactive Play Mode review remains open in the Flame Pillar Demo. | [Comparison](media/flame-pillar-comparison.png) · [Animation](media/flame-pillar.gif) · [Layer composite](media/flame-pillar-layers.png) |
| `holy/resurrection` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 5 and 30 FPS, both 144-frame Full captures matched upstream alpha on the 192 × 160 canvas with foot pivot (96, 140). RGB differed by at most one 8-bit level. One capture used the same stock sprite on both sides and one used an empty mask. All renders used a fixed 120 Hz simulation step. Full and Simplified reproduced every frame on backward seek and ended transparent. Simplified keeps the light shaft, ground ring, body restoration, wings, halo and timed flashes and skips loose feathers and other decorative particles. Runtime checks covered Middle sorting around a SortingGroup, fixed and following foot anchors, upright orientation, same-frame sprite flips, missing-mask fallback, completion and manual stop. All qualities complete in 4.8 seconds at default speed, and Off creates no surfaces. All 390 Full and Simplified regression frames for Holy Pillar and Feather Burst stayed pixel-identical. Gameplay owns the actor pose track and landing dust. Interactive Play Mode review remains open in the Resurrection Demo. | [Comparison](media/resurrection-comparison.png) · [Animation](media/resurrection.gif) · [Layer composite](media/resurrection-layers.png) |
| `holy/feather-burst` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 4 and 30 FPS, all 90 Full frames matched upstream alpha on the 160 × 160 canvas with burst pivot (80, 60). RGB differed by at most one 8-bit level. Full and Simplified reproduced every frame on backward seek and ended transparent. Simplified keeps the flash, air ring, puff and 15 of the 30 feathers while omitting flakes and glints. Runtime checks covered Middle sorting around a SortingGroup, fixed and following center anchors, upright orientation, completion and manual stop. All qualities complete in three seconds at default speed, and Off creates no surfaces. Holy Pillar's 105 Full and 105 Simplified frames stayed pixel-identical after extracting the shared feather code. Interactive Play Mode review remains open in the Feather Burst Demo. | [Comparison](media/feather-burst-comparison.png) · [Animation](media/feather-burst.gif) · [Layer composite](media/feather-burst-layers.png) |
| `holy/sunburst` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 3 and 30 FPS, all 120 Full frames matched upstream alpha on the 128 × 128 canvas with center pivot (64, 64). RGB differed by at most one 8-bit level. Full and Simplified reproduced all frames on backward seek and returned to the first frame at the four-second boundary. Simplified retains the core, corona, rays and traveling glints and skips random outer twinkles. Batch playback verified a single foreground surface with an Upper binding, following and fixed center anchors, upright rendering and cleanup. All three qualities play one four-second cycle at default speed. Off creates no surfaces. Interactive Play Mode review remains open in the Sunburst Demo. | [Comparison](media/sunburst-comparison.png) · [Animation](media/sunburst.gif) |
| `holy/smite` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 9 and 30 FPS, all 84 Full frames matched upstream alpha on the 224 × 176 canvas with ground pivot (112, 148). RGB differed by at most one 8-bit level. Full and Simplified reproduced their frames on backward seek and ended transparent. Batch playback verified Middle sorting around a SortingGroup, fixed and following foot anchors, upright orientation, and cleanup on completion and stop. Simplified retains the mark, bolt, afterimage, shockwaves, cracks and impact flash while skipping decorative particles and chips. All qualities finish at 2.8 seconds at default speed. Off creates no surfaces. Interactive Play Mode review remains open in the Smite Demo. | [Comparison](media/smite-comparison.png) · [Animation](media/smite.gif) · [Layer composite](media/smite-layers.png) |
| `holy/holy-pillar` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 3 and 30 FPS, all 105 Full frames matched upstream alpha on the 192 × 232 canvas with ground pivot (96, 204). RGB differed by at most one 8-bit level. Full and Simplified reproduced their frames on backward seek and ended transparent. Batch playback verified Middle sorting around a SortingGroup, fixed and following foot anchors, upright orientation, and cleanup on completion and stop. Simplified keeps the sun, shaft fan, sigil and timed flashes and skips decorative particles, dust and feathers. All qualities finish at 3.5 seconds at default speed. Off creates no surfaces. Interactive Play Mode review remains open in the Holy Pillar Demo. | [Comparison](media/holy-pillar-comparison.png) · [Animation](media/holy-pillar.gif) · [Layer composite](media/holy-pillar-layers.png) |
| `holy/heal-aoe` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 6 and 30 FPS, all 87 Full frames matched upstream alpha on the 256 × 136 canvas with foot pivot (128, 104). RGB differed by at most one 8-bit level. Full and Simplified reproduced all frames on backward seek and were transparent at the end. Batch playback verified Middle sorting around a SortingGroup, following and fixed foot anchors, upright rendering, natural completion and manual stop. Simplified keeps the seed, release flash and jet, ground wash, expanding ring and rising plus signs while skipping crest decorations and simulated particles. All qualities complete at 2.9 seconds at default speed. Off creates no surfaces. Interactive Play Mode review remains open in the Healing Ring Demo. | [Comparison](media/healing-ring-comparison.png) · [Animation](media/healing-ring.gif) · [Layer composite](media/healing-ring-layers.png) |
| `holy/heal` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and Demo compilation passed. At seed 2 and 30 FPS, all 57 Full frames in each capture matched upstream alpha on the 80 × 104 canvas with foot pivot (40, 92). RGB differed by at most one 8-bit level. One capture used an empty mask and the other used the same stock sprite in both renderers. Both used the 120 Hz simulation step. Full and Simplified reproduced all frames on backward seek, and the end frame was transparent. Batch playback verified Middle sorting against a SortingGroup, both passes following the feet, same-frame sprite flips, missing-mask fallback and cleanup. Simplified keeps the lotus, rising hoop, optional sprite recolor and final flash while skipping spiral motes and their pops and edge stars. All qualities complete at 1.9 seconds at default speed. Off creates no surfaces. Interactive Play Mode review remains open in the Heal Demo. | [Comparison](media/heal-comparison.png) · [Animation](media/heal.gif) · [Layer composite](media/heal-layers.png) |
| `holy/halo` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and updated Demo compilation passed. At seed 5 and 30 FPS, all 60 Full frames in each capture matched upstream alpha on the 56 × 80 canvas with foot pivot (28, 70). RGB differed by at most one 8-bit level. One capture used no actor and the other sampled the same stock sprite in both renderers. Full and Simplified reproduced the cycle boundary and all backward-seek frames. Runtime checks covered Upper sorting against a SortingGroup, upright rendering when facing left, foot following and snapshot placement, same-frame sprite flips, missing-mask fallback, completion and manual stop. Simplified keeps both arcs, their glows, the orbiting glint and optional head lighting. Each quality plays one two-second cycle at default speed. Off creates no surfaces. Interactive Play Mode review remains open in the Halo Demo. | [Comparison](media/halo-comparison.png) · [Animation](media/halo.gif) · [Actor composite](media/halo-actor.png) |
| `holy/blessing` | Unity 2022.3.62f3 package validation, library thumbnail, built-in asset playback and updated Demo compilation passed. At seed 7 and 30 FPS on the 80 × 128 canvas with foot pivot (40, 108), all 90 Full frames matched upstream alpha and RGB differed by at most one 8-bit level in each of two captures. One capture used no sprite mask and the other used the same upstream stock sprite in both renderers. Full and Simplified reproduced all frames on backward seek and at the cycle boundary. The batch playback check verified Middle sorting around a SortingGroup, foot following, same-frame flips, missing-mask fallback and cleanup. Simplified keeps the cone, floor light and available head and shoulder highlights and skips particle work. Each quality runs one 3-second cycle at default speed. Off creates no surfaces. The game owns the pose. Interactive Play Mode review remains open in the Blessing Demo. | [Comparison](media/blessing-comparison.png) · [Animation](media/blessing.gif) · [Layer composite](media/blessing-layers.png) |
| `holy/divine-shield` | Unity 2022.3.62f3 package validation, library thumbnail, asset playback and updated Demo compilation passed. At seed 8 and 30 FPS, all 72 Full frames matched upstream alpha on the 88 × 84 canvas with foot pivot (44, 68). RGB differed by at most one 8-bit level except for 22 channel samples with a difference of two. The reference was drawn directly with the default options and no actor mask. Full and Simplified reproduced every frame on backward seek and matched their first frame at the cycle boundary. Simplified keeps the shield film, lattice, rim and primary highlights and skips seeded glints and motes. Runtime tests covered Middle sorting, a moving foot anchor, same-frame mask scaling and missing-mask fallback. All qualities finish after one 2.4-second cycle at default speed. Off creates no surfaces. The caller owns the defensive pose. A batch composite shows the two passes around a test sprite. Interactive Play Mode review remains open in the `Divine Shield` Demo. | [Comparison](media/divine-shield-comparison.png) · [Unity animation](media/divine-shield.gif) · [Layer composite](media/divine-shield-layers.png) |
| `fire/fire-ring` | Unity 2022.3.62f3 package validation, library thumbnail and built-in asset playback passed. Seed 6 at 30 FPS, 224 × 128 canvas with foot pivot (112, 92). All 117 Full frames matched upstream alpha, and RGB differed by at most one 8-bit level per channel. Full and Simplified reproduced every frame after a backward seek. Simplified retains the foot flash, expanding ring, flame tongues and scorch while skipping the particle simulation. Batch playback verified both Middle passes and the shared anchor following a moving actor. All three qualities completed at 3.9 seconds at default speed, and Off created no sprite surfaces. Interactive Play Mode review of actor overlap remains open. | [Comparison](media/fire-ring-comparison.png) · [Unity animation](media/fire-ring.gif) |
| `arcane/magic-circle-cast` | Unity 2022.3.62f3 package validation, library thumbnail and built-in asset playback passed. Seed 6 at 30 FPS, 200 × 220 canvas with foot pivot (100, 192). All 117 Full frames matched upstream alpha, and each RGB channel differed by at most one 8-bit level. Full and Simplified reproduced all frames after a backward seek. Simplified retains the pen, runes, floor rings, flash, light column and its breakup while omitting the particle simulation. Batch playback checked that both Middle passes render on their respective sides of a moving actor. All qualities complete after 3.9 seconds at default speed. Off creates no sprite surfaces. Visual overlap with a character in interactive Play Mode remains open. | [Comparison](media/magic-circle-cast-comparison.png) · [Unity animation](media/magic-circle-cast.gif) |
| `explosions/small-explosion` | Unity 2022.3.62f3 package validation and built-in asset playback passed. At seed 7 and 30 FPS, all 162 Full frames matched upstream alpha on the 300 × 240 canvas with foot pivot (150, 196). RGB differed by at most one 8-bit level. Full and Simplified reproduced every frame after backward seeks. Simplified keeps the opening flash, shock fronts, glow and scorch. Batch playback verified both Middle sorting passes, movement with the bound actor, equal 5.4-second completion across all qualities and cleanup. Off creates no surfaces. Interactive Play Mode review of actor overlap remains open. | [Comparison](media/small-explosion-comparison.png) · [Unity animation](media/small-explosion.gif) |
| `explosions/big-explosion` | Unity 2022.3.62f3 package validation, Effect Library thumbnail and asset playback passed. At seed 11 and 30 FPS, all 216 Full frames matched upstream alpha on the 360 × 300 canvas with ground pivot (180, 262). RGB differed by at most one 8-bit level except for nine pixels on frames 30, 44 and 49 that differed by two. The three blasts use the original 0, 0.13 and 0.25 s cues at 120 Hz. Full and Simplified reproduced all frames on backward seeks and cleared at 7.2 s. Simplified retains the flashes, shock waves, scorch, column and plume while skipping loose particles, debris and ground fires. All qualities completed at 7.2 s and cleaned up on stop. Off created no surfaces. Batch checks covered seed, palette, glow, stationary foot placement, upright orientation and Middle sorting. Both runtime passes matched preview pixels at 0.25 s. All 624 regression frames for Small Explosion and Meteor matched their previous captures. The Demo uses a lower ground point and 85% scale to fit the rising cloud. The imported Demo passed the foot anchor and framing checks at a 540 px Game view height. Interactive Play Mode review remains open. | [Comparison](media/big-explosion-comparison.png) · [Actor layers](media/big-explosion-layers.png) · [Animation](media/big-explosion.gif) |
| `explosions/barrel-explosion` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, asset playback and imported Demo checks passed. At seed 8 and 30 FPS, all 156 Full frames matched upstream alpha on the 300 × 240 canvas with pivot (150, 204). RGB differed by at most one 8-bit level per channel. With 120 Hz steps and the 0.8 s cue, frame 24 still shows the drum and frame 25 shows the blast (zero-based). Full includes the bouncing lid, tumbling plates and burning fuel. Simplified keeps the shaking drum, flash, wave, scorch, fuel and bouncing lid, with separate seeded paths for the lid and slick and no loose particles. Full and Simplified reproduced all frames on backward seeks and cleared at 5.2 s. All qualities finished at 5.2 s and cleaned up on stop. Off created no surfaces. Checks covered palette, glow, seed, fixed foot placement, upright orientation, Middle sorting and preview versus runtime pixels on both passes at 0.95 s. All 1,056 Full and Simplified regression frames for Small Explosion, Big Explosion and Meteor matched prior captures. The Demo lowers the ground to fit the lid trajectory. Interactive Play Mode review remains open. | [Comparison](media/barrel-explosion-comparison.png) · [Actor layers](media/barrel-explosion-layers.png) · [Animation](media/barrel-explosion.gif) |
| `explosions/dirt-explosion` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset playback and imported Demo checks passed. At seed 3 and 30 FPS, all 108 Full frames matched upstream alpha on the 260 × 240 canvas with ground pivot (130, 206). RGB differed by at most one 8-bit level per channel. Full simulates the V-shaped debris spray, clods breaking up on hard landings and dust fading near the edges at 120 Hz. Simplified keeps the dome, flash, shock wave, floor light and crater without simulating loose particles. Both rendered qualities reproduced all frames on backward seeks and cleared at 3.6 s. All three qualities completed at 3.6 s and cleaned up on stop. Off created no surfaces. Checks covered seed, earth palette, glow, fixed foot placement, upright orientation, Middle sorting and preview versus runtime pixels on both passes at 0.15 s. All 1,368 regression frames for Small Explosion, Big Explosion, Barrel Explosion and Meteor matched prior captures. The Demo lowers the ground to fit the debris. Interactive Play Mode review remains open. | [Comparison](media/dirt-explosion-comparison.png) · [Actor layers](media/dirt-explosion-layers.png) · [Animation](media/dirt-explosion.gif) |
| `explosions/grenade` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, asset playback and imported Demo checks passed. At seed 6 and 30 FPS on a 300 × 200 canvas with pivot (160, 170), all 126 Full frames matched upstream alpha. RGB differed by at most one 8-bit level per channel. The 120 Hz simulation preserves the lob, bounces, roll, fuse and 1.62 s detonation. As in the source, the scorch stays at the ground pivot while the wave, shrapnel and flash follow the grenade’s final X. Simplified keeps the trajectory, fuse glow, flash, ring, wave and scorch without particle or shard simulation. Both rendered qualities reproduced all frames on backward seeks and cleared at 4.2 s. All qualities completed at 4.2 s and cleaned up on stop. Off created no surfaces. Batch checks covered seed, palette, glow, a fixed foot snapshot, upright placement, Middle sorting and preview versus runtime pixels on the front pass at 0.9 s and both passes at 1.75 s. Sprite pivot rounding was below 0.0001 px. All 1,584 regression frames for the four earlier explosions and Meteor matched prior captures. Interactive Play Mode review of the Grenade Demo remains open. | [Comparison](media/grenade-comparison.png) · [Actor layers](media/grenade-layers.png) · [Animation](media/grenade.gif) |
| `explosions/smoke-bomb` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset playback and imported Demo checks passed. At seed 3 and 30 FPS on a 260 × 176 canvas with pivot (130, 156), all 150 Full frames matched upstream alpha. RGB differed by at most one 8-bit level per channel. The canister uses the source’s 240 Hz landing calibration and 120 Hz playback, with a 0.95 s pop. Both visible qualities reproduced every frame on backward seeks and kept transparent outer edges. Simplified keeps the canister, fuse glow, flash and 52 smoke lobes, omitting sparks, grit, dust and vapour. All qualities finish at 5 s and clean up on stop. Off created no surfaces. Checks covered seed, palette, glow, an upright foot snapshot, Middle occlusion and preview versus runtime pixels before and after release. All 1,836 regression frames from the five previous explosions and Meteor matched prior captures. Interactive Play Mode review of the Smoke Bomb button and actor overlap remains open. | [Comparison](media/smoke-bomb-comparison.png) · [Actor layers](media/smoke-bomb-layers.png) · [Animation](media/smoke-bomb.gif) |
| `explosions/implosion` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset playback and imported Demo checks passed. At seed 2 and 30 FPS on 208 × 184 with pivot (104, 92), alpha matched all 50 upstream playback frames. RGB differed by at most one 8-bit level per channel. The 120 Hz simulation preserves the accelerating streaks, spiral grit, 0.8 s collapse and 1.02 s release. Simplified retains the shrinking sphere, rings, trembling core, flash and lights without decorative particles. Both visible qualities reproduced all frames on backward seeks. A Middle binding with follow disabled kept one foreground surface at the original center when the actor moved. Preview and runtime pixels matched at 0.4, 0.9 and 1.1 s. Seed, glow, palette, stop cleanup and 1.65 s duration passed. Off created no surfaces. All 2,136 regression frames from six previous explosions and Meteor matched prior captures. Interactive Play Mode review of the Implosion button remains open. | [Comparison](media/implosion-comparison.png) · [Animation](media/implosion.gif) |
| `explosions/plasma-explosion` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset playback and imported Demo checks passed. At seed 7 and 30 FPS on 224 × 200 with pivot (112, 100), all 51 Full frames matched upstream alpha. After correcting the slow shock ring to the light violet accent, RGB differed by at most one 8-bit level per channel. Both visible qualities reproduced each frame on backward seeks. Simplified keeps the hollowing shell, flash, shock rings, split ring and main arcs without branches, crawling arcs or decorative particles. Preview and runtime matched on the front at 0.1 s and both passes at 0.3 s. Middle sorting, fixed center after actor movement, seed, glow, palette and stop cleanup passed. All qualities finish at 1.7 s. Off created no surfaces. All 2,236 regression frames from seven previous explosions and Meteor matched prior captures. Interactive Play Mode review of the Plasma Explosion button and actor overlap remains open. | [Comparison](media/plasma-explosion-comparison.png) · [Actor layers](media/plasma-explosion-layers.png) · [Animation](media/plasma-explosion.gif) |
| `explosions/firework-burst` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset playback and imported Demo checks passed. At seed 9 and 30 FPS on 240 × 248 with pivot (120, 100), all 108 Full frames matched upstream alpha. RGB differed by at most one 8-bit level per channel. After the 0.42 s ascent, 66 outer stars change from gold to the selected palette after 0.22 s while 26 inner stars stay gold. The 120 Hz simulation keeps 0.34 s of trail history per star. Simplified retains 31 matching paths, the ascent and flash, omitting smoke, sparks, glitter and crackles. Both visible qualities reproduced every frame on backward seeks. Middle sorting and a fixed center after actor movement passed. Preview and runtime matched on the front at 0.1 s and on both passes at 1 s. Seed, glow, palette and stop cleanup passed. All qualities finish at 3.6 s. Off created no surfaces. All 2,338 regression frames from eight earlier explosions and Meteor matched prior captures. Interactive Play Mode review of the Firework Burst button and actor overlap remains open. | [Comparison](media/firework-burst-comparison.png) · [Actor layers](media/firework-burst-layers.png) · [Animation](media/firework-burst.gif) |
| `explosions/firework-rocket` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset playback and imported Demo checks passed. At seed 12 and 30 FPS on 300 × 300 with pivot (150, 288), all 114 Full playback frames matched upstream alpha. RGB differed by at most one 8-bit level per channel. The rocket sways for 1.05 s and bursts at its tip into nine falling gold trails with 1.15 s of history at 120 Hz. Simplified keeps all nine trajectories with thinner trails and skips smoke, sparks, glitter and crackles. Both visible qualities reproduced every frame on backward seeks and kept the frame edges clear. Middle sorting, actor overlap, a fixed launch point after actor movement, seed, glow, palette and stop cleanup passed. Preview and runtime matched on the front at 0.1 s and both passes at 1.7 s. The original blank endpoint assertion was incorrect. At 3.8 s both raw renders still have 89 pixels with nonzero alpha, peaking at 10/255. The timeline stops sampling there and playback cleans up in all qualities. Off created no surfaces. Interactive Play Mode review of the Firework Rocket button and actor overlap remains open. | [Comparison](media/firework-rocket-comparison.png) · [Actor layers](media/firework-rocket-layers.png) · [Animation](media/firework-rocket.gif) |
| `explosions/cartoon-pow` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, asset playback and imported Demo playback passed. At seed 5 and 30 FPS on 184 × 144 with pivot (92, 72), all 32 Full frames (0–31) matched upstream alpha. RGB differed by at most one 8-bit level per channel. The burst slams in at 0.05 s, the letters drop in sequence and the star contracts from 0.66 to 0.8 s. Simplified keeps the burst, lettering, action lines, ring and flash but omits sparks and trailing stars. Both visible qualities reproduced every frame on reverse seeks. Preview and runtime matched at 0.1, 0.4 and 0.7 s. The upright foreground covered the actor center and retained its snapshot after actor movement. Custom text survived variant reload. Seed, glow, palette, empty text, stop cleanup and 1.05 s completion passed. Off created no surfaces. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/cartoon-pow-comparison.png) · [Animation](media/cartoon-pow.gif) |
| `explosions/nuke` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset playback and imported Demo checks passed. Seed 5 at 30 FPS, 400 × 320, ground pivot (200, 284). All 270 Full frames matched upstream alpha. RGB differed by at most one 8-bit level except for six pixels on frames 21 and 25 that differed by two. Both visible qualities had clear edges, matched the last visible frame (254) and reproduced 13 reverse seeks. Both Middle passes matched preview and runtime at 0, 0.2, 0.7, 1.6 and 5.7 s. Actor overlap, fixed ground placement after movement, upright orientation, seed, palette, glow, stop and 9 s completion passed. The ninth swatch holds the upstream dust color. Simplified keeps the flash, fireball, shocks, rolling cap and column, omitting the condensation skirt and loose particles. Off created no surfaces. Interactive Play Mode review of the Nuke button and actor overlap remains open. | [Comparison](media/nuke-comparison.png) · [Actor layers](media/nuke-layers.png) · [Animation](media/nuke.gif) |
| `ice/frost-nova` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in playback and imported Demo checks passed. At seed 4, reach 104 and 30 FPS on 288 × 192 with pivot (144, 150), all 102 Full frames matched bare upstream alpha. RGB differed by at most one 8-bit level per channel. Both visible qualities reproduced every reverse seek and kept the edges clear. Both Middle passes matched preview and runtime at seven samples from 0 to 3.1 s, including frames 12 and 13 across release. Actor overlap, fixed foot snapshot after movement, reach 72 variant, seed, palette, glow, stop and 3.4 s completion passed. Simplified retains the snowflake, flash, wave, three rings of crystals and melting frost. Without the loose particles its last visible frame is 95 instead of 101. Off created no surfaces. Interactive Play Mode review of the button and overlap is open. Upstream act cues remain separate from the bare effect, including caster poses, dust and camera shake at 0.42 s, target freeze at 0.66 s and thaw at 2.9 s. | [Comparison](media/frost-nova-comparison.png) · [Actor layers](media/frost-nova-layers.png) · [Animation](media/frost-nova.gif) |
| `ice/ice-spikes` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 3, reach 172, height 56, 30 FPS, 264 × 112, pivot (24, 96). All 90 Full frames matched upstream alpha. RGB differed by at most one 8-bit level per channel. Both visible qualities had clear edges and reproduced all 90 frames on reverse seeks. Both Middle passes matched preview and runtime at nine samples including the 1.36 s flash and 1.42 s breakup. Verified foot snapshot after movement, actor overlap, right and upward playback, a 120 × 40 variant, stop cleanup and 3 s completion. Simplified keeps the wave, staggered blades, flash and moving panes, skipping small fragments and vapour. Its last visible frame is 79 versus 88 for Full. Off created no surfaces. Unity logged a TLS certificate error but completed the local checks with exit code 0. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/ice-spikes-comparison.png) · [Actor layers](media/ice-spikes-layers.png) · [Animation](media/ice-spikes.gif) |
| `ice/ice-shatter` | Unity 2022.3.62f3 package validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 6 at 30 FPS, 224 × 112, pivot (68, 90). All 84 Full frames matched upstream alpha and RGB differed by at most one 8-bit level per channel. The 15 nontransparent edge pixels across the sequence also occur upstream. Both visible qualities reproduced all 84 frames on reverse seeks. Preview and runtime matched for both Middle passes at 11 samples spanning the 0.26 s hit, second cracks at 0.4 s, 0.62 s flash, 0.68 s burst and settling debris. Rightward and upward playback, fixed foot snapshot after actor movement, overlap, seed, palette, glow, stop cleanup and 2.8 s completion passed. Simplified keeps the block, cracks, flash and large tumbling pieces but omits loose particles and skid marks. Last visible frames were 81 for Full and 62 for Simplified. Off created no surfaces. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/ice-shatter-comparison.png) · [Actor layers](media/ice-shatter-layers.png) · [Animation](media/ice-shatter.gif) |
| `ice/ice-crystal` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 21, height 34, 30 FPS, 96 × 100, pivot (48, 92). All 90 Full frames and both Middle passes matched upstream alpha with at most one 8-bit level of RGB difference per channel. The crystal bobs and turns 60° per cycle. Full and Simplified had clear edges, reproduced all reverse seeks and matched the first frame when sampled at 3 s. Preview and runtime matched both layers at 13 times. Verified overlap, fixed foot snapshot after movement, upright playback, height 46 variant, seed, glow, palette and stop cleanup. Simplified omits the orbiting motes and retains the facets, glints and floor light. Off created no surfaces. All qualities completed at 3 s. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/ice-crystal-comparison.png) · [Actor layers](media/ice-crystal-layers.png) · [Animation](media/ice-crystal.gif) |
| `ice/snowflake-burst` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 8, count 9, 30 FPS, 140 × 120, pivot (70, 106). All 96 Full frames matched upstream alpha with at most one 8-bit level of RGB difference per channel. Both visible qualities had clear edges and reproduced all 96 reverse seeks. Preview and runtime matched at 14 times including frames 4 and 5 across the 0.16 s release. Verified a single Upper pass, actor overlap, fixed foot snapshot after movement, upright playback, a six-flake variant, seed, palette, glow, stop and cleanup. Simplified keeps the flash, ring and spinning snowflakes but skips loose particles and final stars. Last visible frames were 93 for Full and 87 for Simplified. Off created no surfaces. All qualities completed at 3.2 s. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/snowflake-burst-comparison.png) · [Actor layer](media/snowflake-burst-layers.png) · [Animation](media/snowflake-burst.gif) |
| `ice/icicle-fall` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 4, 30 FPS, 152 × 120, pivot (76, 100). After correcting the width of the snap flash on frames 19–21, all 78 Full frames and both Middle passes matched upstream alpha with at most one 8-bit level of RGB difference per channel. Both visible qualities had clear edges and reproduced all reverse seeks. Preview and runtime matched both layers at 19 times through the drip, snap, fall, impact and thaw. Verified overlap, fixed foot snapshot after movement, upright playback, seed 19 variant, palette, glow, stop and cleanup. Simplified retains the icicle, ring, flash, tumbling panes and frost but skips loose particles, vapour and falling droplets. Last visible frames were 73 for Full and 71 for Simplified. Off created no surfaces. All qualities completed at 2.6 s. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/icicle-fall-comparison.png) · [Actor layers](media/icicle-fall-layers.png) · [Animation](media/icicle-fall.gif) |
| `ice/ice-lance` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 13, length 40, 30 FPS, 176 × 64, pivot (146, 32). All 24 Full frames matched upstream alpha with at most one 8-bit level of RGB difference per channel after matching the accumulated clock and local puff sampling. Full and Simplified matched preview and runtime across all 24 frames, reproduced reverse seeks, had clear edges and matched frame zero at 0.8 s. Verified a single Upper pass, actor overlap, tip follow and snapshot, rightward, upward and downward playback, length 32 variant, seed, palette, glow and stop cleanup. Simplified retains the spear, fins, pulse, rings and tapered wake and skips puffs, shards and streaks. Off created no surfaces. All qualities completed at 0.8 s. The direction sheet combines Unity frames with a sample actor. Interactive Play Mode review of the Demo button and moving projectile overlap remains open. `moves/ice-lance-throw` is separate. | [Comparison](media/ice-lance-comparison.png) · [Actor and directions](media/ice-lance-layers.png) · [Animation](media/ice-lance.gif) |
| `ice/frost-breath` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 11, spread 0.21, power 1, 30 FPS, 184 × 104, pivot (12, 50). All 36 Full frames and both Middle passes matched upstream alpha. Maximum RGB differences were 2 levels for combined, 2 for back and 1 for front on an 8-bit scale. Both visible qualities reproduced every reverse seek and frame zero at 1.2 s. Preview and runtime matched both layers across all 36 frames. Verified mouth follow and snapshot, actor overlap, rightward and upward directions, spread 0.15 and power 0.85 variant, seed, glow, palette, stop and cleanup. Simplified keeps the gust, cone lighting and mouth flare and skips puffs, snow, streaks and crystals. Off created no surfaces. All qualities completed at 1.2 s. Interactive Play Mode review of the Demo button and mouth overlap remains open. | [Comparison](media/frost-breath-comparison.png) · [Actor layers](media/frost-breath-layers.png) · [Animation](media/frost-breath.gif) |
| `ice/blizzard-vortex` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 17, height 80, 30 FPS, 128 × 116, pivot (64, 102). All 60 Full frames and both Middle passes matched upstream alpha. Two combined pixels differed by two red levels on an 8-bit scale, one in front on frame 2 and one behind on frame 36. All other channel differences were at most one level. Full and Simplified had clear edges, reproduced every reverse seek and matched frame zero when sampled at 2 s. Both layers matched preview and runtime across 60 frames. Verified foot follow and snapshot, upright placement, overlap, height 64 variant, seed, glow, palette, stop and cleanup. Simplified keeps the rotating bands, funnel, ground drift and lighting but skips orbiters, spray and top clouds. Off created no surfaces. All qualities completed at 2 s. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/blizzard-vortex-comparison.png) · [Actor layers](media/blizzard-vortex-layers.png) · [Animation](media/blizzard-vortex.gif) |
| `ice/freeze` | Unity 2022.3.62f3 batch validation, built-in asset and imported Demo playback passed. At seed 5 and 30 FPS, the 176 × 128 canvas with pivot (88, 108) used the same 24 × 38 stock actor as upstream. Full and both Middle passes matched alpha on all 120 frames and the transparent 4 s endpoint. RGB differed by at most one 8-bit level. Full and Simplified passed reverse seeks and preview/runtime comparisons with clear borders. Verified follow and snapshot placement, same-frame sprite, flip, color and projection changes, mask loss and restoration, variant playback, palette, seed, stop and cleanup. Simplified retains the frost climb, facets, cracks, light, flying panes and thaw without decorative particles. Off created no surfaces. All qualities finished at 4 s. The Demo uses 1.65× scale to fit its taller actor. Gameplay owns poses, hit stop and shake. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/freeze-comparison.png) · [Actor layers](media/freeze-layers.png) · [Animation](media/freeze.gif) |
| `fire/fireball` | Unity 2022.3.62f3 package validation and built-in asset playback passed. At seed 5 and 30 FPS, all 36 frames matched upstream alpha on the 136 × 56 canvas with the head pivot (112, 28). RGB differed by at most one 8-bit level except for two pixels on frame 18 with a difference of two. Full and Simplified matched after seeking backward and at the cycle boundary. Simplified keeps the head, flame tongues and glow. Off uses no surfaces. All qualities finish after one 1.2-second cycle at default speed. Runtime checks covered the world anchor and a rotated direction. The standalone effect uses one directional pass. Fireball Throw integration is pending. | [Comparison](media/fireball-comparison.png) · [Unity animation](media/fireball.gif) |
| `arcane/spell-charge` | Unity 2022.3.62f3 package validation and built-in asset playback passed. At seed 5 and 30 FPS, all 48 frames matched upstream alpha on the 120 × 86 canvas with foot pivot (44, 80). RGB differed by at most one 8-bit level. Full and Simplified reproduced every frame after seeking backward. Simplified keeps the orb, contracting rings, pulse flash and glow. Off uses no surfaces. Each runtime call plays one 1.6-second cycle at default speed. The standalone art draws in front with a foot anchor. The upstream actor poses and Fireball Throw's Middle cast integration remain separate tasks. | [Comparison](media/spell-charge-comparison.png) · [Unity animation](media/spell-charge.gif) |
| `impacts/hit-flash` | Unity 2022.3.62f3 package validation and imported Demo compilation passed. Seed 17, 80 × 64, foot pivot (40, 54), 30 FPS, with the same upstream stand-in in both previews. All 15 actor-composited frames matched alpha and RGB differed by at most one 8-bit level. Full and Simplified reproduce their frames after seeking backward. Runtime checks covered foreground sorting, actor movement, scale and rotation, same-frame sprite changes and flips, unreadable-texture fallback, and cleanup. Simplified retains all flash beats and uses three comic lines instead of seven. Off creates no surfaces. All three qualities complete at 0.5 seconds. The visual Play Mode check remains open in the `Hit Flash` Demo. Gameplay hit pose, hit stop and camera shake remain caller-owned. | [Comparison](media/hit-flash-comparison.png) · [Unity animation](media/hit-flash.gif) |
| `impacts/ground-slam` | Unity 2022.3.62f3 package validation and imported Demo compilation passed. Seed 5, 288 × 208, foot pivot (144, 164), 30 FPS. All 96 playback frames matched upstream alpha and RGB differed by at most one 8-bit level. Full and Simplified reproduced the same frames after seeking backward and forward. Batch validation checked both passes around the actor's sorting order and the contact position after the actor moved. Simplified keeps the crater, cracks, arcs, shock fronts and flash. Off creates no surfaces, and all qualities complete at 3.2 seconds. The in-editor visual overlap check remains open in the `Ground Slam` Demo. | [Comparison](media/ground-slam-comparison.png) · [Unity animation](media/ground-slam.gif) |
| `impacts/crit-hit` | Unity 2022.3.62f3 package validation and imported Demo compilation passed. Seed 3, 216 × 136, pivot (84, 106), 30 FPS. Alpha matched all 27 playback frames and RGB differed by at most one 8-bit level. Backward seeks reproduced the same frames. Simplified keeps the starburst, ring and flare. Off uses no surface. All qualities last 0.9 seconds at default speed. Parry remained pixel-identical across 30 frames in both Full and Simplified after extracting shared code. | [Comparison](media/crit-hit-comparison.png) · [Unity animation](media/crit-hit.gif) |
| `impacts/blunt-hit` | Unity 2022.3.62f3 package validation and imported Demo compilation passed. Seed 9, 128 × 88, pivot (64, 72), 30 FPS. Alpha matched across all 27 playback frames. Six pixel samples differed by two 8-bit RGB levels, and all other samples differed by at most one. Re-seeking reproduced the same frames for seeds 9, 17 and 52. Simplified keeps the flash, wedges and glow and skips dust and clods. Off uses no surface. All three qualities last 0.9 seconds at default speed. | [Comparison](media/blunt-hit-comparison.png) · [Unity animation](media/blunt-hit.gif) |
| `impacts/bullet-impact` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 6, 30 FPS, 152 × 100, pivot (116, 84), height 24 and stone `#5b5079`. All 42 playback frames and the transparent 1.4 s endpoint matched upstream alpha. The rear pass matched RGBA exactly. Full and the front pass differed by at most one 8-bit RGB level. Full and Simplified had clear edges and passed reverse seeks and preview/runtime comparisons. Verified Middle sorting, follow and snapshot, upward rotation, height 32 and stone color variant playback, seed, palette, glow, stop and cleanup. Simplified keeps the flash, half-ring, cracks and cooling mark without sparks, grit, dust or smoke. Off created no surfaces. All qualities finished at 1.4 s. The layered sheet uses a reference wall. Interactive Play Mode review of the Demo button and overlap remains open. | [Comparison](media/bullet-impact-comparison.png) · [Wall layers](media/bullet-impact-layers.png) · [Animation](media/bullet-impact.gif) |
| `impacts/heavy-landing` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 14, 30 FPS, 176 × 80, foot pivot (88, 60), stone `#4a3f69`. Across 48 playback frames and the transparent 1.6 s endpoint, the rear layer matched upstream RGBA exactly. The front and combined Full images matched alpha throughout and differed by at most one RGB level in four frames. Full and Simplified passed reverse seeks, preview/runtime comparisons and edge checks. Verified upright placement, Middle overlap, follow and snapshot, stone color variant, seed, palette, glow, stop and cleanup. Simplified retains the dent, cracks, both dust rings and flash without loose particles or rocks. Off created no surfaces. All qualities finished at 1.6 s. Ground Slam matched its previous output across 96 frames in both qualities and all three passes after sharing cracks and rock drawing. Gameplay owns the pose, hit stop and shake. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/heavy-landing-comparison.png) · [Actor layers](media/heavy-landing-layers.png) · [Animation](media/heavy-landing.gif) |
| `impacts/impact-frame` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. At seed 19 and 64 lines, Full and Simplified matched upstream RGBA exactly for all nine frames at 30 FPS and the 0.3 s endpoint. The 320 × 180 canvas has pivot (160, 90). Frames 0–1 are opaque, 2–3 invert the colors, 4–7 reveal the scene as the lines retreat and frame 8 is clear. No decorative particles or glow. Verified reverse seeks, preview/runtime parity, centered Upper sorting, upright follow and snapshot, line limits, seed, two-color variant with 32 lines, stop and cleanup. Off created no surface. All qualities finished at 0.3 s. Camera framing stays with the caller. Interactive Play Mode review of the Demo button and scene framing remains open. | [Comparison](media/impact-frame-comparison.png) · [Single-play flash](media/impact-frame.gif) |
| `impacts/ricochet` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 8, 30 FPS, 232 × 84, ground pivot (64, 60), stone `#5b5079`. Full and both Middle passes matched upstream alpha across all 33 playback frames and the transparent 1.1 s endpoint. RGB differences were at most one 8-bit level. Checked the incoming tracer, 0.05 s contact, outgoing tracer, cooling skid, reverse seeks, preview/runtime parity, follow and snapshot placement, rotation, stone variant, palette, seed, glow, stop and cleanup. Simplified retains the tracers, flash, half-ring and skid without loose sparks, grit or dust. Off created no surfaces. All qualities finished at 1.1 s. Interactive Play Mode review of the Demo button and overlap remains open. | [Comparison](media/ricochet-comparison.png) · [Ground layers](media/ricochet-layers.png) · [Animation](media/ricochet.gif) |
| `impacts/shield-block` | Unity 2022.3.62f3 batch validation, Effect Library thumbnail, built-in asset and imported Demo playback passed. Seed 12, 30 FPS, 148 × 104, foot pivot (40, 88). Compared frames 0–32 and the transparent 1.1 s endpoint against upstream. Middle back matched RGBA exactly. Front and Full matched alpha exactly with RGB differences of at most one 8-bit level. Checked both ripples, the cell fade from 0.5 s, overlap with actor 2, upright follow and snapshot placement, reverse seeks, preview/runtime parity, independent spark palette variant, seed, glow, stop and cleanup. Simplified omits sparks and motes. Off created no surfaces. All qualities finished at 1.1 s. The Demo scales the dome to 1.65× for its taller actor. The asset keeps the upstream scale. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/shield-block-comparison.png) · [Dome layers](media/shield-block-layers.png) · [Animation](media/shield-block.gif) |
| `lightning/ball-lightning` | Unity 2022.3.62f3 batch validation, built-in asset, preview and imported Demo playback passed. Seed 9, 30 FPS, 136 × 104, ground pivot (68, 92). Full matched upstream alpha on frames 0–119 and the 4 s endpoint, including all 38 nonzero edge samples. RGB differed by at most one 8-bit level. Full and Simplified matched frame zero at 4 s and reproduced all reverse seeks and runtime frames. Both kept the tapering wake, arcs and ground discharge on frames 62–65. Simplified skips motes and bouncing sparks. Off created no surfaces. All qualities completed one cycle at 4 s. Verified single Upper sorting, upright foot follow and snapshot, explicit origin, separate spark palette variant, seed, glow, stop and cleanup. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/ball-lightning-comparison.png) · [Animation](media/ball-lightning.gif) |
| `lightning/chain-lightning` | Unity 2022.3.62f3 batch validation, asset playback, preview and imported Demo passed. Seed 3, 30 FPS, 248 × 104, foot pivot (40, 82). Full and both Middle passes matched upstream alpha on frames 0–53 and the transparent 1.8 s endpoint. RGB differed by at most one 8-bit level. All borders were clear. Verified three fixed hops, restrikes, actor 2 overlap, scorch and trace fade, reverse seeks, foot follow and snapshot, independent spark palette variant, seed, glow, stop and cleanup. Simplified retains links, flashes, ground arcs and scorches without particles. Off created no surfaces. All qualities completed at 1.8 s. The Demo scales the effect by 32/18 to match its four sprites. All 120 Ball Lightning Full frames matched the previous Unity RGBA captures exactly. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/chain-lightning-comparison.png) · [Actor layers](media/chain-lightning-layers.png) · [Animation](media/chain-lightning.gif) |
| `lightning/charge-up` | Unity 2022.3.62f3 batch validation, asset playback, preview and imported Demo passed. Seed 4, 30 FPS, 272 × 184, foot pivot (124, 148). Full and both Middle passes matched upstream alpha on frames 0–80 and the transparent 2.7 s endpoint. RGB differed by at most one 8-bit level. Borders were clear. Verified actor 2, custom sprite swaps, inner edge light, the 0.07 s silhouette flash, missing and unreadable sprite fallback, reverse seeks, foot follow and snapshot, seed, glow, both palettes, stop and cleanup. Simplified keeps the pulsing core, rings, mask and bolts without particles. Off created no surfaces. Default charge is 1.6 s followed by 1.1 s of release. A 1.2 s variant finished at 2.3 s. Thumbnail timing tracks the release. Demo scale is 32/18 for its sprite. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/charge-up-comparison.png) · [Actor layers](media/charge-up-layers.png) · [Animation](media/charge-up.gif) |
| `lightning/electrified` | Unity 2022.3.62f3 batch validation, asset playback, preview and imported Demo passed. Seed 5, 30 FPS, 108 × 92, foot pivot (54, 76). Compared frames 0–59 and the 2 s wrap. Full and Middle back matched upstream alpha. Front alpha was one level lower at (58, 41) and (46, 56) on frame 41 only. RGB differed by at most one 8-bit level in every pass. Borders were clear. Verified jolts on frames 3, 22 and 41, reverse seeks, foot follow and snapshot, same-frame sprite changes on both passes, missing and unreadable mask fallback, palette variants, speed, stop and cleanup. Simplified keeps the outline, recolor and arcs without sparks. Off created no surfaces. One cycle lasts 2 s at default speed. The editor uses actor 2 when no actor is selected. Demo scale is 32/18 for its sprite. All 120 Ball Lightning Full frames matched the previous Unity RGBA captures. Interactive Play Mode review of the Demo button and actor overlap remains open. | [Comparison](media/electrified-comparison.png) · [Actor layers](media/electrified-layers.png) · [Animation](media/electrified.gif) |
| `impacts/parry` | Unity 2022.3.62f3 package validation and imported Demo compilation passed. Seed 11, 200 × 112, pivot (100, 96), 30 FPS. All 30 playback frames matched upstream alpha, and RGB differed by at most one 8-bit level. Backward seeks reproduced the captured frames. Simplified keeps the blade flash, star and ring. Off uses no surface. All three quality levels last one second at default speed. | [Comparison](media/parry-comparison.png) · [Unity animation](media/parry.gif) |
| `impacts/hit-spark` | Unity 2022.3.62f3 package validation, quality and backward-seek checks passed. Seed 4, 136 × 80, pivot (44, 64), 30 FPS. All 15 playback frames matched upstream alpha, and RGB differed by at most one 8-bit level. | [Comparison](media/hit-spark-comparison.png) · [Unity animation](media/hit-spark.gif) |
| `melee/heavy-cleave` | Verified in Unity and accepted in Play Mode. | [Comparison](media/heavy-cleave-unity-comparison.gif) |

For byte comparisons, use upstream `renderFrames(...).frames[i].clear` RGBA data. The sprite-sheet exporter multiplies color by alpha when pasting each frame. Unity one-shots finish at their duration, so compare frames sampled before that endpoint.

## Upstream catalog

## arcane

- [ ] `arcane/arcane-beam`
- [ ] `arcane/arcane-missiles`
- [ ] `arcane/arcane-orb`
- [ ] `arcane/blink-in`
- [ ] `arcane/blink-out`
- [x] `arcane/magic-circle-cast`
- [ ] `arcane/mana-burst`
- [ ] `arcane/portal`
- [ ] `arcane/rune-circle`
- [x] `arcane/spell-charge`
- [ ] `arcane/star-fall`
- [ ] `arcane/time-stop`

## critters

- [ ] `critters/bat`
- [ ] `critters/bird`
- [ ] `critters/butterfly`
- [ ] `critters/eyeball`
- [ ] `critters/fish-school`
- [ ] `critters/flying-skull`
- [ ] `critters/frog`
- [ ] `critters/ghost`
- [ ] `critters/jellyfish`
- [ ] `critters/slime`
- [ ] `critters/snake`
- [ ] `critters/wisp`

## explosions

- [x] `explosions/barrel-explosion`
- [x] `explosions/big-explosion`
- [x] `explosions/cartoon-pow`
- [x] `explosions/dirt-explosion`
- [x] `explosions/firework-burst`
- [x] `explosions/firework-rocket`
- [x] `explosions/grenade`
- [x] `explosions/implosion`
- [x] `explosions/nuke`
- [x] `explosions/plasma-explosion`
- [x] `explosions/small-explosion`
- [x] `explosions/smoke-bomb`

## fire

- [x] `fire/brazier`
- [x] `fire/campfire`
- [x] `fire/candle`
- [x] `fire/fire-breath`
- [x] `fire/fire-ring`
- [x] `fire/fire-tornado`
- [x] `fire/fireball`
- [x] `fire/flame-pillar`
- [x] `fire/flamethrower`
- [x] `fire/meteor`
- [x] `fire/spirit-flame`
- [x] `fire/torch`

## holy

- [x] `holy/blessing`
- [x] `holy/divine-shield`
- [x] `holy/feather-burst`
- [x] `holy/halo`
- [x] `holy/heal-aoe`
- [x] `holy/heal`
- [x] `holy/holy-pillar`
- [x] `holy/resurrection`
- [x] `holy/smite`
- [x] `holy/sunburst`

## ice

- [x] `ice/blizzard-vortex`
- [x] `ice/freeze`
- [x] `ice/frost-breath`
- [x] `ice/frost-nova`
- [x] `ice/ice-crystal`
- [x] `ice/ice-lance`
- [x] `ice/ice-shatter`
- [x] `ice/ice-spikes`
- [x] `ice/icicle-fall`
- [x] `ice/snowflake-burst`

## impacts

- [x] `impacts/blunt-hit`
- [x] `impacts/bullet-impact`
- [x] `impacts/crit-hit`
- [x] `impacts/ground-slam`
- [x] `impacts/heavy-landing`
- [x] `impacts/hit-flash`
- [x] `impacts/hit-spark`
- [x] `impacts/impact-frame`
- [x] `impacts/parry`
- [x] `impacts/ricochet`
- [x] `impacts/shield-block`

## lightning

- [x] `lightning/ball-lightning`
- [x] `lightning/chain-lightning`
- [x] `lightning/charge-up`
- [x] `lightning/electrified`
- [ ] `lightning/lightning-strike`
- [ ] `lightning/plasma-ball`
- [ ] `lightning/spark-arc`
- [ ] `lightning/storm-cloud`
- [ ] `lightning/tesla-coil`
- [ ] `lightning/thunderclap`
- [ ] `lightning/zap-hit`

## melee

- [ ] `melee/claw-swipe`
- [ ] `melee/dagger-flurry`
- [ ] `melee/double-slash`
- [ ] `melee/hammer-smash`
- [x] `melee/heavy-cleave`
- [ ] `melee/scythe-reap`
- [ ] `melee/spear-sweep`
- [ ] `melee/spin-slash`
- [ ] `melee/sword-slash`
- [ ] `melee/thrust`
- [ ] `melee/uppercut`
- [ ] `melee/whip-crack`

## moves

- [ ] `moves/arrow-shot`
- [ ] `moves/dash-strike`
- [ ] `moves/earth-stomp`
- [x] `moves/fireball-throw` — verified. See [comparison and layering notes](#fireball-throw-comparison).
- [ ] `moves/ground-pound`
- [ ] `moves/holy-smite`
- [ ] `moves/ice-lance-throw`
- [ ] `moves/lightning-call`
- [ ] `moves/meteor-call`
- [ ] `moves/pistol-shots`
- [ ] `moves/rocket-launcher`
- [ ] `moves/sword-combo`

## nature

- [ ] `nature/acid-splash`
- [ ] `nature/boulder`
- [ ] `nature/earth-spike`
- [ ] `nature/healing-bloom`
- [ ] `nature/leaf-storm`
- [ ] `nature/poison-cloud`
- [ ] `nature/quake`
- [ ] `nature/root-snare`
- [ ] `nature/spore-burst`
- [ ] `nature/thorns`
- [ ] `nature/tornado`
- [ ] `nature/toxic-puddle`
- [ ] `nature/vine-whip`

## pickups

- [ ] `pickups/chest-open`
- [ ] `pickups/coin-spin`
- [ ] `pickups/collect-burst`
- [ ] `pickups/crystal-shard`
- [ ] `pickups/gem-spin`
- [ ] `pickups/heart-pickup`
- [ ] `pickups/key-glint`
- [ ] `pickups/loot-beam`
- [ ] `pickups/potion`
- [ ] `pickups/power-star`
- [ ] `pickups/xp-orb`

## projectiles

- [ ] `projectiles/arrow`
- [ ] `projectiles/bullet-tracer`
- [ ] `projectiles/cannonball`
- [ ] `projectiles/energy-disc`
- [ ] `projectiles/flare`
- [ ] `projectiles/homing-missile`
- [ ] `projectiles/laser-bolt`
- [ ] `projectiles/magic-missile`
- [ ] `projectiles/muzzle-pistol`
- [ ] `projectiles/muzzle-shotgun`
- [ ] `projectiles/muzzle-smg`
- [ ] `projectiles/plasma-shot`
- [ ] `projectiles/rocket`

## scifi

- [ ] `scifi/emp-blast`
- [ ] `scifi/energy-core`
- [ ] `scifi/force-field`
- [ ] `scifi/glitch`
- [ ] `scifi/hologram`
- [ ] `scifi/jetpack`
- [ ] `scifi/laser-grid`
- [ ] `scifi/scanner`
- [ ] `scifi/teleporter-pad`
- [ ] `scifi/tractor-beam`
- [ ] `scifi/warp-in`
- [ ] `scifi/warp-out`

## shadow

- [ ] `shadow/black-hole`
- [ ] `shadow/curse`
- [ ] `shadow/dark-explosion`
- [ ] `shadow/eclipse`
- [ ] `shadow/grasping-hands`
- [ ] `shadow/hex-sigil`
- [ ] `shadow/life-steal`
- [ ] `shadow/necro-skulls`
- [ ] `shadow/shadow-flames`
- [ ] `shadow/shadow-tendrils`
- [ ] `shadow/soul-drain`
- [ ] `shadow/void-orb`

## spawn

- [ ] `spawn/coin-drop`
- [ ] `spawn/disintegrate`
- [ ] `spawn/dissolve-burn`
- [ ] `spawn/egg-hatch`
- [ ] `spawn/poof`
- [ ] `spawn/respawn-beam`
- [ ] `spawn/shatter-death`
- [ ] `spawn/soul-rise`
- [ ] `spawn/spawn-portal`
- [ ] `spawn/summon-rise`

## status

- [ ] `status/bleeding`
- [ ] `status/burning`
- [ ] `status/charmed`
- [ ] `status/confused`
- [ ] `status/cursed`
- [ ] `status/frozen`
- [ ] `status/haste`
- [ ] `status/petrified`
- [ ] `status/poisoned`
- [ ] `status/rage`
- [ ] `status/sleep`
- [ ] `status/slowed`
- [ ] `status/stunned`

## transitions

- [ ] `transitions/blinds`
- [ ] `transitions/burn-away`
- [ ] `transitions/crt-off`
- [ ] `transitions/diamond-wipe`
- [ ] `transitions/glitch-wipe`
- [ ] `transitions/iris`
- [ ] `transitions/pixel-dissolve`
- [ ] `transitions/shatter-wipe`
- [ ] `transitions/slash-wipe`
- [ ] `transitions/star-iris`

## ui

- [ ] `ui/achievement`
- [ ] `ui/coin-collect`
- [ ] `ui/combo-counter`
- [ ] `ui/confetti`
- [ ] `ui/countdown`
- [ ] `ui/crit-number`
- [ ] `ui/damage-number`
- [ ] `ui/exclamation`
- [ ] `ui/health-bar-hit`
- [ ] `ui/heart-lost`
- [ ] `ui/level-up`
- [ ] `ui/quest-complete`

## water

- [ ] `water/bubbles`
- [ ] `water/drip`
- [ ] `water/fountain`
- [ ] `water/geyser`
- [ ] `water/rain-splash`
- [ ] `water/ripples`
- [ ] `water/splash`
- [ ] `water/water-jet`
- [ ] `water/water-orb`
- [ ] `water/waterfall`
- [ ] `water/wave-crash`
- [ ] `water/whirlpool`

## weather

- [ ] `weather/aurora`
- [ ] `weather/blizzard`
- [ ] `weather/cherry-blossoms`
- [ ] `weather/clouds`
- [ ] `weather/falling-leaves`
- [ ] `weather/fireflies`
- [ ] `weather/fog`
- [ ] `weather/god-rays`
- [ ] `weather/rain`
- [ ] `weather/shooting-stars`
- [ ] `weather/snow`
- [ ] `weather/storm`
