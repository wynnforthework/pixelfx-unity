# PixelFX for Unity

[简体中文](README.md) · **English**

Procedural pixel art for Unity with **244 upstream effects**. Preview effects, save variants or [create original effects](#create-an-original-effect) in the Effect Library, then play the same assets at runtime. Your scripts and assets stay in your game’s `Assets` folder across package upgrades.

The sample project uses **Unity 2022.3.62f3**, which was used to verify installation, compilation, and editor preview.

## Effect previews

![Heavy Cleave in upstream PixelFX and Unity](docs/media/heavy-cleave-unity-comparison.gif)

| Heavy Cleave | Fireball Throw | Thunderclap |
| --- | --- | --- |
| ![Heavy Cleave slash and ground impact](docs/media/heavy-cleave.gif) | ![Fireball charge, flight, and impact](docs/media/fireball-throw.gif) | ![Lightning radiating from a shock ring](docs/media/thunderclap.gif) |

<details>
<summary>Browse all 244 built-in effects by category</summary>

| Category | Count | Select a name to view its GIF |
| --- | ---: | --- |
| Arcane | 12 | [Arcane Beam](docs/media/arcane-beam.gif) · [Arcane Missiles](docs/media/arcane-missiles.gif) · [Arcane Orb](docs/media/arcane-orb.gif) · [Blink In](docs/media/blink-in.gif) · [Blink Out](docs/media/blink-out.gif) · [Magic Circle Cast](docs/media/magic-circle-cast.gif) · [Mana Burst](docs/media/mana-burst.gif) · [Portal](docs/media/portal.gif) · [Rune Circle](docs/media/rune-circle.gif) · [Spell Charge](docs/media/spell-charge.gif) · [Star Fall](docs/media/star-fall.gif) · [Time Stop](docs/media/time-stop.gif) |
| Critters | 12 | [Bat](docs/media/bat.gif) · [Bird](docs/media/bird.gif) · [Butterfly](docs/media/butterfly.gif) · [Eyeball](docs/media/eyeball.gif) · [Fish School](docs/media/fish-school.gif) · [Flying Skull](docs/media/flying-skull.gif) · [Frog](docs/media/frog.gif) · [Ghost](docs/media/ghost.gif) · [Jellyfish](docs/media/jellyfish.gif) · [Slime](docs/media/slime.gif) · [Snake](docs/media/snake.gif) · [Wisp](docs/media/wisp.gif) |
| Explosions | 12 | [Barrel Explosion](docs/media/barrel-explosion.gif) · [Big Explosion](docs/media/big-explosion.gif) · [Cartoon POW](docs/media/cartoon-pow.gif) · [Dirt Explosion](docs/media/dirt-explosion.gif) · [Firework Burst](docs/media/firework-burst.gif) · [Firework Rocket](docs/media/firework-rocket.gif) · [Grenade](docs/media/grenade.gif) · [Implosion](docs/media/implosion.gif) · [Nuke](docs/media/nuke.gif) · [Plasma Explosion](docs/media/plasma-explosion.gif) · [Small Explosion](docs/media/small-explosion.gif) · [Smoke Bomb](docs/media/smoke-bomb.gif) |
| Fire | 12 | [Brazier](docs/media/brazier.gif) · [Campfire](docs/media/campfire.gif) · [Candle](docs/media/candle.gif) · [Fire Breath](docs/media/fire-breath.gif) · [Fire Ring](docs/media/fire-ring.gif) · [Fire Tornado](docs/media/fire-tornado.gif) · [Fireball](docs/media/fireball.gif) · [Flame Pillar](docs/media/flame-pillar.gif) · [Flamethrower](docs/media/flamethrower.gif) · [Meteor](docs/media/meteor.gif) · [Spirit Flame](docs/media/spirit-flame.gif) · [Torch](docs/media/torch.gif) |
| Holy | 10 | [Blessing](docs/media/blessing.gif) · [Divine Shield](docs/media/divine-shield.gif) · [Feather Burst](docs/media/feather-burst.gif) · [Halo](docs/media/halo.gif) · [Heal](docs/media/heal.gif) · [Healing Ring](docs/media/healing-ring.gif) · [Holy Pillar](docs/media/holy-pillar.gif) · [Resurrection](docs/media/resurrection.gif) · [Smite](docs/media/smite.gif) · [Sunburst](docs/media/sunburst.gif) |
| Ice | 10 | [Blizzard Vortex](docs/media/blizzard-vortex.gif) · [Freeze](docs/media/freeze.gif) · [Frost Breath](docs/media/frost-breath.gif) · [Frost Nova](docs/media/frost-nova.gif) · [Ice Crystal](docs/media/ice-crystal.gif) · [Ice Lance](docs/media/ice-lance.gif) · [Ice Shatter](docs/media/ice-shatter.gif) · [Ice Spikes](docs/media/ice-spikes.gif) · [Icicle Fall](docs/media/icicle-fall.gif) · [Snowflake Burst](docs/media/snowflake-burst.gif) |
| Impacts | 11 | [Blunt Hit](docs/media/blunt-hit.gif) · [Bullet Impact](docs/media/bullet-impact.gif) · [Critical Hit](docs/media/crit-hit.gif) · [Ground Slam](docs/media/ground-slam.gif) · [Heavy Landing](docs/media/heavy-landing.gif) · [Hit Flash](docs/media/hit-flash.gif) · [Hit Spark](docs/media/hit-spark.gif) · [Impact Frame](docs/media/impact-frame.gif) · [Parry](docs/media/parry.gif) · [Ricochet](docs/media/ricochet.gif) · [Shield Block](docs/media/shield-block.gif) |
| Lightning | 11 | [Ball Lightning](docs/media/ball-lightning.gif) · [Chain Lightning](docs/media/chain-lightning.gif) · [Charge Up](docs/media/charge-up.gif) · [Electrified](docs/media/electrified.gif) · [Lightning Strike](docs/media/lightning-strike.gif) · [Plasma Ball](docs/media/plasma-ball.gif) · [Spark Arc](docs/media/spark-arc.gif) · [Storm Cloud](docs/media/storm-cloud.gif) · [Tesla Coil](docs/media/tesla-coil.gif) · [Thunderclap](docs/media/thunderclap.gif) · [Zap Hit](docs/media/zap-hit.gif) |
| Melee | 12 | [Claw Swipe](docs/media/claw-swipe.gif) · [Dagger Flurry](docs/media/dagger-flurry.gif) · [Double Slash](docs/media/double-slash.gif) · [Hammer Smash](docs/media/hammer-smash.gif) · [Heavy Cleave](docs/media/heavy-cleave.gif) · [Scythe Reap](docs/media/scythe-reap.gif) · [Spear Sweep](docs/media/spear-sweep.gif) · [Spin Slash](docs/media/spin-slash.gif) · [Sword Slash](docs/media/sword-slash.gif) · [Thrust](docs/media/thrust.gif) · [Uppercut](docs/media/uppercut.gif) · [Whip Crack](docs/media/whip-crack.gif) |
| Moves | 12 | [Arrow Shot](docs/media/arrow-shot.gif) · [Dash Strike](docs/media/dash-strike.gif) · [Earth Stomp](docs/media/earth-stomp.gif) · [Fireball Throw](docs/media/fireball-throw.gif) · [Ground Pound](docs/media/ground-pound.gif) · [Holy Smite](docs/media/holy-smite.gif) · [Ice Lance Throw](docs/media/ice-lance-throw.gif) · [Lightning Call](docs/media/lightning-call.gif) · [Meteor Call](docs/media/meteor-call.gif) · [Pistol Shots](docs/media/pistol-shots.gif) · [Rocket Launcher](docs/media/rocket-launcher.gif) · [Sword Combo](docs/media/sword-combo.gif) |
| Nature | 13 | [Acid Splash](docs/media/acid-splash.gif) · [Boulder](docs/media/boulder.gif) · [Earth Spike](docs/media/earth-spike.gif) · [Healing Bloom](docs/media/healing-bloom.gif) · [Leaf Storm](docs/media/leaf-storm.gif) · [Poison Cloud](docs/media/poison-cloud.gif) · [Quake](docs/media/quake.gif) · [Root Snare](docs/media/root-snare.gif) · [Spore Burst](docs/media/spore-burst.gif) · [Thorns](docs/media/thorns.gif) · [Tornado](docs/media/tornado.gif) · [Toxic Puddle](docs/media/toxic-puddle.gif) · [Vine Whip](docs/media/vine-whip.gif) |
| Pickups | 11 | [Chest Open](docs/media/chest-open.gif) · [Coin Spin](docs/media/coin-spin.gif) · [Collect Burst](docs/media/collect-burst.gif) · [Crystal Shard](docs/media/crystal-shard.gif) · [Gem Spin](docs/media/gem-spin.gif) · [Heart Pickup](docs/media/heart-pickup.gif) · [Key Glint](docs/media/key-glint.gif) · [Loot Beam](docs/media/loot-beam.gif) · [Potion](docs/media/potion.gif) · [Power Star](docs/media/power-star.gif) · [XP Orb](docs/media/xp-orb.gif) |
| Projectiles | 13 | [Arrow](docs/media/arrow.gif) · [Bullet Tracer](docs/media/bullet-tracer.gif) · [Cannon Shot](docs/media/cannonball.gif) · [Energy Disc](docs/media/energy-disc.gif) · [Homing Missile](docs/media/homing-missile.gif) · [Laser Bolt](docs/media/laser-bolt.gif) · [Magic Missile](docs/media/magic-missile.gif) · [Pistol Shot](docs/media/muzzle-pistol.gif) · [Plasma Shot](docs/media/plasma-shot.gif) · [Rocket](docs/media/rocket.gif) · [Shotgun Blast](docs/media/muzzle-shotgun.gif) · [Signal Flare](docs/media/flare.gif) · [SMG Burst](docs/media/muzzle-smg.gif) |
| Sci-fi | 12 | [EMP Blast](docs/media/emp-blast.gif) · [Energy Core](docs/media/energy-core.gif) · [Force Field](docs/media/force-field.gif) · [Glitch](docs/media/glitch.gif) · [Hologram](docs/media/hologram.gif) · [Jetpack](docs/media/jetpack.gif) · [Laser Grid](docs/media/laser-grid.gif) · [Scanner](docs/media/scanner.gif) · [Teleporter Pad](docs/media/teleporter-pad.gif) · [Tractor Beam](docs/media/tractor-beam.gif) · [Warp In](docs/media/warp-in.gif) · [Warp Out](docs/media/warp-out.gif) |
| Shadow | 12 | [Black Hole](docs/media/black-hole.gif) · [Curse](docs/media/curse.gif) · [Dark Explosion](docs/media/dark-explosion.gif) · [Eclipse](docs/media/eclipse.gif) · [Grasping Hands](docs/media/grasping-hands.gif) · [Hex Sigil](docs/media/hex-sigil.gif) · [Life Steal](docs/media/life-steal.gif) · [Necro Skulls](docs/media/necro-skulls.gif) · [Shadow Flames](docs/media/shadow-flames.gif) · [Shadow Tendrils](docs/media/shadow-tendrils.gif) · [Soul Drain](docs/media/soul-drain.gif) · [Void Orb](docs/media/void-orb.gif) |
| Spawn and despawn | 10 | [Coin Drop](docs/media/coin-drop.gif) · [Disintegrate](docs/media/disintegrate.gif) · [Dissolve Burn](docs/media/dissolve-burn.gif) · [Egg Hatch](docs/media/egg-hatch.gif) · [Poof](docs/media/poof.gif) · [Respawn Beam](docs/media/respawn-beam.gif) · [Shatter Death](docs/media/shatter-death.gif) · [Soul Rise](docs/media/soul-rise.gif) · [Spawn Portal](docs/media/spawn-portal.gif) · [Summon Rise](docs/media/summon-rise.gif) |
| Status | 13 | [Bleeding](docs/media/bleeding.gif) · [Burning](docs/media/burning.gif) · [Charmed](docs/media/charmed.gif) · [Confused](docs/media/confused.gif) · [Cursed](docs/media/cursed.gif) · [Frozen](docs/media/frozen.gif) · [Haste](docs/media/haste.gif) · [Petrified](docs/media/petrified.gif) · [Poisoned](docs/media/poisoned.gif) · [Rage](docs/media/rage.gif) · [Sleep](docs/media/sleep.gif) · [Slowed](docs/media/slowed.gif) · [Stunned](docs/media/stunned.gif) |
| Transitions | 10 | [Blinds](docs/media/blinds.gif) · [Burn Away](docs/media/burn-away.gif) · [CRT Off](docs/media/crt-off.gif) · [Diamond Wipe](docs/media/diamond-wipe.gif) · [Glitch Wipe](docs/media/glitch-wipe.gif) · [Iris](docs/media/iris.gif) · [Pixel Dissolve](docs/media/pixel-dissolve.gif) · [Shatter Wipe](docs/media/shatter-wipe.gif) · [Slash Wipe](docs/media/slash-wipe.gif) · [Star Iris](docs/media/star-iris.gif) |
| UI | 12 | [Achievement](docs/media/achievement.gif) · [Coin Collect](docs/media/coin-collect.gif) · [Combo Counter](docs/media/combo-counter.gif) · [Confetti](docs/media/confetti.gif) · [Countdown](docs/media/countdown.gif) · [Crit Number](docs/media/crit-number.gif) · [Damage Number](docs/media/damage-number.gif) · [Exclamation](docs/media/exclamation.gif) · [Health Bar Hit](docs/media/health-bar-hit.gif) · [Heart Lost](docs/media/heart-lost.gif) · [Level Up](docs/media/level-up.gif) · [Quest Complete](docs/media/quest-complete.gif) |
| Water | 12 | [Bubbles](docs/media/bubbles.gif) · [Drip](docs/media/drip.gif) · [Fountain](docs/media/fountain.gif) · [Geyser](docs/media/geyser.gif) · [Rain Splash](docs/media/rain-splash.gif) · [Ripples](docs/media/ripples.gif) · [Splash](docs/media/splash.gif) · [Water Jet](docs/media/water-jet.gif) · [Water Orb](docs/media/water-orb.gif) · [Waterfall](docs/media/waterfall.gif) · [Wave Crash](docs/media/wave-crash.gif) · [Whirlpool](docs/media/whirlpool.gif) |
| Weather | 12 | [Aurora](docs/media/aurora.gif) · [Blizzard](docs/media/blizzard.gif) · [Cherry Blossoms](docs/media/cherry-blossoms.gif) · [Clouds](docs/media/clouds.gif) · [Falling Leaves](docs/media/falling-leaves.gif) · [Fireflies](docs/media/fireflies.gif) · [Fog](docs/media/fog.gif) · [God Rays](docs/media/god-rays.gif) · [Rain](docs/media/rain.gif) · [Shooting Stars](docs/media/shooting-stars.gif) · [Snow](docs/media/snow.gif) · [Storm](docs/media/storm.gif) |

</details>

## Install and run the demo

In Unity, choose **Window > Package Manager > + > Add package from git URL** and paste the URL for the full catalog.

```text
https://github.com/wynnforthework/pixelfx-unity.git?path=/Packages/com.pixelfx.unity#v1.0.0
```

- **Offline installation.** Download the `.tgz` attachment from [GitHub Releases](https://github.com/wynnforthework/pixelfx-unity/releases) and select **Add package from tarball**. To use a local checkout, choose **Add package from disk** and select `Packages/com.pixelfx.unity/package.json`.
- **Upgrades.** For Git installs, change the tag at the end of the `com.pixelfx.unity` URL in `Packages/manifest.json`. Use `#v0.1.0` to reproduce the early, smaller catalog. If your project uses Shuriken, [read the migration notes](docs/authoring.md#upgrading-a-project-that-used-shuriken) and back up the scripts, assets and their `.meta` files before upgrading. If an old imported Demo still calls `PixelFxLibrary.Shuriken`, back it up and remove the old button or replace the sample script before upgrading to avoid a compile error.
- **Demo.** Import **PixelFX Demo** from the package’s **Samples** tab or open the repository root in Unity. Choose **Tools > PixelFX > Open Demo**. If prompted to import or **Update Demo Script**, reopen the menu after compilation. Enter Play Mode to switch effects. **Open Heavy Cleave Demo** also shows Heavy Cleave on its own.

GitHub Actions publishes one release per push to `main` that changes `Packages/com.pixelfx.unity/`, incrementing the patch number by default. Changes confined to docs or project `Assets` skip publication. Projects pinned to a tag stay on that version until you upgrade.

## Create an original effect

Use **Save As Variant** to change colors, speed or placement. For a new shape, motion or particle behavior, start with the basic template.

1. Open **Tools > PixelFX > Effect Library** and click **+ New Effect**. Try the name `Storm Pulse` and ID `original/storm-pulse`. Set the category, canvas, pivot and duration.
2. After Unity compiles, preview the glowing dot and expanding particles under **Originals**. Find `StormPulseEffect.cs` and `storm-pulse.asset` in `Assets/PixelFX/Originals/StormPulse/`. A fresh package install starts with an empty **Originals** list.
3. Edit the generated C# file directly or select the original and click **Copy for AI**. Paste the result into Codex with a request like this one.

   > Edit only the C# in this original’s folder. Shrink the dot for 0.2 seconds, then burst into a ring of blue arcs. Expose radius and particle count. Keep the arcs in Simplified. Scrubbing back to the same time with the same seed should give the same frame.

4. After compilation, check the start, burst and final frame on the timeline. Save variations under `Assets/PixelFX/Variants/` to keep several looks.

This repository ignores the Originals folder. Keep your own backup or version the originals, variants and corresponding `.meta` files in your game’s repository. Copy them together when moving between projects. The release package includes only official effects. [Authoring guide](docs/authoring.md#project-originals)

## Preview and author variants

![Unity Effect Library with the effect grid, playback timeline, and parameter controls](docs/media/effect-library.png)

Open **Tools > PixelFX > Effect Library**. The dropdown beside the search box offers **All**, **Built-in** for upstream ports, **Variants** for saved variants, and **Originals** for effects authored in your project. Search the selected category by effect name, ID, category or variant name. Select a tile to play, pause, step or scrub its animation in Edit Mode. Tweaks affect the preview draft. **Save As Variant** creates an asset under `Assets`, switches to the **Variants** filter, and selects the new asset. **Update Variant** writes the draft back to the selected user asset and supports Undo. Distance, secondary target and quality are preview controls.

<details>
<summary>Effect parameters, actor layers and demo notes</summary>

Select **Cartoon POW** and edit **Text** to replace `POW!` with a short word like `BAM!`. Clear the field to show just the burst. The upstream pixel font supports English letters, digits and selected punctuation. Other characters occupy a space. The variant saves the text.

In **Nuke**, the first eight palette swatches control the fire and the ninth controls dust. The **Nuke** Demo button starts the effect at the actor’s feet and holds the blast at that position as the actor moves.

In **Frost Nova**, use **Reach (px)** to adjust how far the wave and three rings of crystals spread. Variants can store a reach of 48–120 pixels (default 104). Release stays at 0.42 s and playback lasts 3.4 s.

**Ice Spikes** erupts along the playback direction from a fixed ground point. The blades flash together at 1.36 s and break at 1.42 s. Variants store **Reach (px)** from 60 to 180 (default 172) and **Height (px)** from 16 to 66 (default 56).

In **Ice Shatter**, a strike from the left sends two waves of cracks across the block before it breaks at 0.68 s. With **Middle** layering, the block and fragments appear in front of the actor, with frost and ice dust behind.

**Ice Crystal** bobs once and turns 60° every 3 seconds. Variants store **Hover Height (px)** from 24 to 48 (default 34). With **Middle** layering, the shadow, pool of light and distant motes sit behind the actor. The crystal and nearby motes appear in front.

**Snowflake Burst** gathers frost 48 pixels above the foot anchor. At 0.16 s a white flash sends spinning six-armed snowflakes outward. Variants store the **Snowflakes** count from 1 to 18 (default 9). The Demo uses **Upper** to draw in front of the actor and fixes the anchor at the initial foot position.

**Icicle Fall** drips, trembles, snaps and shatters on the ground at about 0.94 s. The Demo fixes the impact point at the actor’s initial foot position. With **Middle** layering, the shadow, floor frost and far arc appear behind the actor. The icicle, fragments and near arc appear in front.

**Ice Lance** anchors at the tip. Each play runs one 0.8 s cycle of the pulse, cold rings and frost trail. Variants store **Lance Length (px)** from 24 to 46 (default 40). Move the projectile in game code, set `Direction` for its heading and bind the tip transform with `Upper` to follow it in front of the actor.

**Frost Breath** emits from the mouth along the supplied direction for a 1.2 s cycle. With **Middle** layering, the gust and large billows pass behind the actor. The mouth flare, brighter puffs, snow and crystals appear in front. Variants store the half-angle **Spread (rad)** from 0.08 to 0.24 (default 0.21) and the **Puff Speed** multiplier from 0.6 to 1.15 (default 1). Simplified skips puffs and decorative particles.

**Blizzard Vortex** anchors at the feet and runs a 2 s cycle. With **Middle** layering, wind bands and crystals pass behind and in front of the actor as they orbit. Variants store **Vortex Height (px)** from 48 to 80 (default 80). Simplified keeps the bands, funnel, snowdrift and cold light and skips loose flakes, crystals and clouds.

**Bullet Impact** anchors at the foot of a wall and hits from the left by default. Variants store **Impact Height (px)** from 16 to 36 (default 24) and **Stone Color** for the chips, dust and scorch mark. **Middle** places smoke and dust behind the reference, with sparks, chips and the cooling mark in front. Simplified retains the flash, half-ring and mark. All three qualities finish at 1.4 s.

**Ricochet** anchors at the ground contact point. The tracer strikes at 0.05 s and skips away as the skid cools from its far end. With **Middle** sorting, the skid and dust sit behind the actor while the tracer, flash and sparks pass in front. Variants store **Stone Color** for grit and dust. Simplified keeps the tracer, flash, half-ring and skid. All qualities finish at 1.1 s.

**Shield Block** anchors at the feet. With **Middle** sorting, the actor hides the far grid while the near dome, impact flash and two ripples appear in front. Cells start fading at 0.5 s. Use **Spark Palette** to save separate spark colors in a variant. Simplified omits sparks and motes. All qualities finish at 1.1 s. The Demo scales the dome to 1.65× for its taller actor. The built-in asset keeps the upstream scale.

**Ball Lightning** drifts along a closed path above a ground anchor and strikes the floor on frames 62–65. Choose **Upper** to keep the orb and ground flash in front of a bound actor. **Spark Palette** controls the bouncing sparks independently. Simplified keeps the orb, wake, arcs and ground strike while omitting motes and sparks. At default speed each runtime play lasts one 4 s cycle. Enable looping in the Effect Library for continuous preview.

**Chain Lightning** jumps from the caster’s hand to three fixed points in sequence. Choose **Middle** to place smoke and scorches behind the actors and arcs and flashes in front. The whole chain can follow the caster or stay at the cast position. **Spark Palette** controls the plasma sparks. Simplified keeps arcs, flashes and scorches while omitting particles. All qualities finish at 1.8 s at default speed.

**Charge Up** gathers arcs at the caster’s hand and releases eight bolts and two expanding rings. Set **Charge Duration** from 0.1 to 4 s (default 1.6 s) and tune **Spark Palette** independently. The release lasts 1.1 s at default speed. Choose **Middle** to place floor light and smoke behind the actor. A Simple SpriteRenderer with a readable texture lights up along the edge nearest the core and flashes on release. The core, bolts and rings also play without a mask.

**Electrified** jolts on frames 3, 22 and 41 of a 2 s cycle. Bind a Simple SpriteRenderer with a readable texture using **Middle**. The outline and floor glow appear behind the actor. Arcs jump along its silhouette in front, and each flash preserves the sprite’s shading. Simplified omits the sparks. The Effect Library shows a sample actor when none is selected. Runtime playback keeps the glow and ground arcs if the mask is unavailable.

**Lightning Strike** charges a ground sigil and strikes at 0.76, 1.04 and 1.26 s. With **Middle** sorting, the far half of the sigil and the ground cracks sit behind the actor. The near half, bolts and impact flashes appear in front. **Spark Palette** controls the plasma sparks. Simplified keeps all three strikes, ground arcs and cooling scorch while omitting particles. All qualities finish at 3 s at default speed. The Demo scales the effect to 0.72× to fit the full bolt.

**Plasma Ball** sends filaments from a pulsing core to the glass, where they split into small branches. Use **Tendrils** to set the count from 1 to 24 (default 9) and save the count and palette as a variant. The lamp stays upright with its base on the ground. Simplified keeps the core and contact flashes and omits the branches and glow along each filament. Enable **Loop** for continuous preview. Each runtime play lasts one 3-second cycle at default speed.

**Spark Arc** climbs between two rods, stretches and snaps at 1.42 s. The rods cool as the narrow gap at the base begins to flicker again. Use **Palette** for the arc and **Spark Palette** for sparks and molten drops. Simplified keeps the arc, flash and cooling rods while omitting smoke, sparks and drops. Each play lasts 2 seconds at default speed. Enable **Loop** for continuous preview.

**Storm Cloud** lights up slanting rain with flashes inside the cloud. A bolt strikes the ground at about 1.73 s. Set the cloud and rain colors with **Cloud Palette** and **Rain Palette**. Use **Palette** for lightning and **Spark Palette** for impact sparks. Variants save all four palettes. Simplified keeps every third raindrop, the flashes and the bolt while omitting splashes, low wisps and sparks. Each play lasts 3 seconds at default speed. Enable **Loop** for continuous preview.

**Tesla Coil** sends arcs from both sides of a steel ring. Bolts strike the ground on the right at 0.47 s and on the left at 1.57 s. Use **Copper Palette** and **Steel Palette** for the winding and ring, and **Palette** and **Spark Palette** for the arcs and sparks. Variants save all four palettes. Simplified keeps the main arcs, impacts and scorch marks while omitting corona, short streamers, smoke and sparks. Each play lasts 2.4 seconds at default speed. Enable **Loop** for continuous preview.

**Thunderclap** flashes at 0.12 s and sends eight bolts out from the caster. With **Middle** sorting, the far ground ring, scorch marks and smoke appear behind the actor. The near ring and bolts appear in front. Bind a Simple SpriteRenderer with a readable texture to flash the caster’s silhouette. Bolts and rings still play without a mask. Set the ground ring radius with **Reach (px)** from 32 to 120 (default 104) and adjust the electric sparks with **Spark Palette**. Simplified skips particles. Playback lasts 1.9 s at default speed. The game controls poses, hit stop and camera shake.

**Claw Swipe** draws three cuts 0.04 s apart in front of the attacker. Each closes from both ends and leaves a fading dotted scar. The Demo uses `Upper` to draw over the actor, with the origin at the feet. Set `Direction` to rotate the attack. Use `Palette` for the cuts and `Spark Palette` for the sparks. Simplified keeps the cuts and glints and skips sparks, flecks and drips.

**Dagger Flurry** alternates six cuts at 0.055 s intervals, then sweeps across the attacker at 0.37 s. The Demo draws the blades in front with `Upper` and anchors them at the feet. Use `Direction` to rotate the sequence, `Palette` for the blades and `Spark Palette` for the sparks. Simplified keeps the crescents, glints and dotted trails while skipping sparks, slivers and stars.

**Double Slash** opens with a downward cut and swings back up at 0.14 s. Both blades flash white as they cross at 0.152 s, leaving a dotted X that fades away. The Demo anchors the effect at the attacker’s feet and draws it in front with `Upper`. Set `Direction` to rotate both cuts. Adjust `Palette` for the blades and `Spark Palette` for the sparks. Simplified keeps the cuts, flash and trails and skips decorative particles.

**Hammer Smash** hits the ground at 0.15 s. The Demo anchors the swing at the attacker’s feet. With `Middle`, the actor covers the far half of the ring and the dust. The near half, hammer trail, dome and rocks draw in front. Use `Direction` to rotate the attack and `Stone Color` to tint the ground, rocks and dust. Simplified keeps the swing, ring, flash, dome and cracks. [Compare actor layers](docs/media/hammer-smash-layers.png)

**Scythe Reap** swings from right to left between 0.08 and 0.42 s. After a brief hold, the tail tears into curling wisps and cold vapour. The Demo anchors `Middle` at the attacker’s feet. The darker far edge and vapour pass behind the actor, while the bright near edge and glints draw in front. Each wisp keeps the layer where it left the blade. Simplified retains the crescent, glints and tearing edge. [Compare actor layers](docs/media/scythe-reap-layers.png)

**Spear Sweep** swings from behind the legs across the front in 0.13 s. Dust keeps rolling along the ground after the tip flashes. The Demo anchors `Middle` at the attacker’s feet. The far edge and dust pass behind the actor, while the near edge, grit and sparks draw in front. Adjust `Palette` for the blade, `Spark Palette` for sparks and `Stone Color` for dust and grit. Simplified keeps the blade, glint and dotted trail. [Compare actor layers](docs/media/spear-sweep-layers.png)

**Spin Slash** circles the actor in 0.17 s with a thinner echo just behind the blade. The closed ring flashes white, expands and fades into dots. The Demo anchors the effect at the attacker’s feet and uses `Middle` to draw the far arc behind the actor and the near arc in front. `Radius (px)` ranges from 24 to 64 and defaults to 46. `Palette` controls the blade and `Spark Palette` controls the sparks. Simplified keeps both arcs, the flash and the dotted trail without particles. [Compare actor layers](docs/media/spin-slash-layers.png)

**Sword Slash** sweeps forward in 0.06 s with a thinner inner arc following 0.017 s later. The tip flashes as the blade cools from white to deep blue and leaves a dotted trail. The Demo uses `Upper` to draw the slash in front of the attacker with the pivot at their feet. `Radius (px)` ranges from 24 to 52 and defaults to 42. `Palette` controls the blade and `Spark Palette` controls the sparks. Simplified keeps both arcs, the glint and the trail without particles. [Compare the original and actor preview](docs/media/sword-slash-comparison.png)

**Thrust** sends seven streaks from the hand toward a point. At 0.07 s a four-point star flashes at the tip and a ring expands forward. The Demo anchors the effect at the attacker’s feet and draws it in front with `Upper`. `Reach (px)` sets the distance from the hand to the tip. It ranges from 32 to 96 and defaults to 66. `Palette` controls the streaks and `Spark Palette` controls the sparks. Simplified keeps the streaks, flashes and ring while omitting speed lines and particles. [Compare the original and actor preview](docs/media/thrust-comparison.png)

**Uppercut** sweeps upward from the ground. At 0.076 s an outlined star bursts at the tip of the crescent, then turns and shrinks as a ring expands around it. The Demo anchors the effect at the attacker’s feet and draws it in front with `Upper`. Use `Outline Color` for the star’s border, `Palette` for the main colors and `Spark Palette` for sparks. Simplified keeps the crescent, star, ring and flashes while omitting speed lines, burst rays and particles. [Compare the original and actor preview](docs/media/uppercut-comparison.png)

**Whip Crack** sends a loop racing along the whip. At 0.21 s the tip flashes white and sheds a ring of air as the whip sags and retracts. The Demo anchors it at the attacker’s feet and draws it in front with `Upper`. `Whip Length (px)` ranges from 40 to 96 and defaults to 76. `Palette` controls the whip and `Spark Palette` controls the sparks. Simplified keeps the whip, tip trail, flash and ring while omitting afterimages, slivers and particles. [Compare the original and actor preview](docs/media/whip-crack-comparison.png)

**Arrow** uses the tip as its pivot and faces `Direction`. Bind the tip to a moving anchor with `Upper` to keep the arrow in front of the actor. Each runtime play lasts one 0.6 s cycle at default speed. Enable **Loop** for continuous preview in the Effect Library. Arrow and Arrow Shot both expose colors for the fletching, wood, steel and wind. Simplified keeps the flutter and glint and drops the wind streaks and eddies. The **Arrow** button in the Demo shows a moving tip. [Animation](docs/media/arrow.gif) · [Frame comparison](docs/media/arrow-comparison.png)

**Bullet Tracer** draws a white-hot round with a trail that cools from gold to red. Use **Trail Length (px)** to adjust the default 120-pixel trail. In Full, **Smoke Palette** controls the smoke colors and **Spark Speed** adjusts how fast sparks fall behind the round. Simplified keeps the slug, bright core and cooling trail. Each runtime play lasts one 0.6 s cycle at default speed. Set `Direction` for facing and move the anchor in your game, as shown by the **Bullet Tracer** button in the Demo. [Animation](docs/media/bullet-tracer.gif) · [Frame comparison](docs/media/bullet-tracer-comparison.png)

**Cannon Shot** places the pivot on the ground below the muzzle. The iron ball follows an arc while the smoke rolls out and fades. Adjust **Muzzle Height (px)** from 8 to 24 pixels (default 12) and set the **Smoke Palette** and **Iron Palette** separately. Set `Direction.x` below zero to fire left. Bind with `Upper` to draw the whole effect in front of the actor. Simplified keeps the flash and ball and omits smoke and sparks. Default playback lasts 3.8 seconds. Select **Cannon Shot** in the Demo to preview it. [Animation](docs/media/cannonball.gif) · [Frame comparison](docs/media/cannonball-comparison.png)

**Energy Disc** spins around its hub for one 0.5 s cycle per play at default speed. Adjust **Disc Radius (px)** and **Teeth** to change the default 9 px radius and 8 teeth. In Full, **Spark Drift (px/s)** sets the speed input for the spark wake (default 220). Simplified keeps the spinning teeth, spiral core, filaments and glow and skips the sparks and speed lines. Set `Direction` for facing and move the anchor to control flight, as shown by the **Energy Disc** button in the Demo. [Animation](docs/media/energy-disc.gif) · [Frame comparison](docs/media/energy-disc-comparison.png)

**Signal Flare** rises from the ground for 0.85 s, bursts into a red star and burns for 3.1 s. Sparks fall as the smoke disperses. Adjust **Burst Height (px)** from 80 to 180 pixels (default 150) and change the **Smoke Palette** independently. Bind with `Upper` to launch at the actor’s feet and draw in front. Simplified keeps the ascent, flash and pulsing star and omits smoke and sparks. All three qualities finish at 5 s by default. Select **Signal Flare** in the Demo to preview it. [Animation](docs/media/flare.gif) · [Frame comparison](docs/media/flare-comparison.png)

**Homing Missile** locks onto the target’s feet at launch and follows a preset accelerating arc for 1.15 s. The impact point stays fixed if the target moves. Bind the target with `Middle` to draw the scorch and far shock arc behind the actor and the near arc and blast in front. Adjust the metal, smoke and stone colors independently. Simplified keeps the missile, jet, flash, shock ring and scorch. All three qualities finish at 3.8 s by default. Select **Homing Missile** in the Demo to see the overlap. [Animation](docs/media/homing-missile.gif) · [Frame comparison](docs/media/homing-missile-comparison.png) · [Actor layers](docs/media/homing-missile-layers.png)

**Laser Bolt** sends red pulses along a white-hot core. Adjust **Beam Length (px)** from 12 to 96 pixels (default 40) while the head stays anchored. Full adds spiralling sparks and a broken trail. Simplified keeps the pulses, glint and glow. Each play runs one 0.5 s cycle at default speed. Set `Direction` for facing and move the head anchor to control travel, as shown by **Laser Bolt** in the Demo. [Animation](docs/media/laser-bolt.gif) · [Frame comparison](docs/media/laser-bolt-comparison.png)

**Magic Missile** charges for 0.2 s, then weaves forward for 0.62 s with a twisting violet ribbon. **Launch Height (px)** sets the hand height above the caster’s feet (default 26). **Reach (px)** changes the horizontal distance (default 112) while preserving flight time. Set `Direction.x` below zero to cast left. Simplified keeps the orb, ribbon, burst and expanding ring and skips decorative particles. All qualities finish at 1.9 s by default. Select **Magic Missile** in the Demo to preview it. [Animation](docs/media/magic-missile.gif) · [Frame comparison](docs/media/magic-missile-comparison.png)

**Pistol Shot** flashes for two frames, then smoke curls upward and the spent casing bounces behind the shooter. Place the anchor on the ground directly below the muzzle. Set **Muzzle Height (px)** from 12 to 32 (default 26) and use a negative `Direction.x` to fire left. **Palette**, **Smoke Palette** and **Brass Palette** control the flash, smoke and casing colors. Simplified keeps the flash and afterglow. All qualities finish at 1.8 s by default. In the Demo, choose **Pistol Shot** for a single muzzle flash or **Pistol Shots** for three rounds with tracers and impacts. [Animation](docs/media/muzzle-pistol.gif) · [Frame comparison](docs/media/muzzle-pistol-comparison.png)

**Shotgun Blast** sends ten pellet streaks through a fan of flame and rolling smoke. A red shell ejects after 0.42 s and bounces behind the shooter. Place the anchor on the ground below the muzzle. Set **Muzzle Height (px)** from 18 to 32 (default 26) and use a negative `Direction.x` to fire left. **Palette**, **Smoke Palette** and **Shell Palette** control the flash, smoke and shell colors. Simplified keeps the fan and afterglow. All qualities finish at 3.2 s by default. Select **Shotgun Blast** in the Demo to preview it. [Animation](docs/media/muzzle-shotgun.gif) · [Frame comparison](docs/media/muzzle-shotgun-comparison.png)

**SMG Burst** fires 12 rounds per second with a different muzzle flash for each shot. Wisps from the previous two cycles drift over the muzzle as spent brass bounces behind it. Place the anchor on the ground below the muzzle and set **Muzzle Height (px)** from 12 to 32 (default 26). Use a negative `Direction.x` to fire left. **Palette**, **Smoke Palette** and **Brass Palette** control the flash, smoke and casing colors. Simplified keeps the flashes and afterglow. Each runtime play covers one cycle (one second by default). Enable looping in the Effect Library for sustained fire or select **SMG Burst** in the Demo for one cycle. [Animation](docs/media/muzzle-smg.gif) · [Frame comparison](docs/media/muzzle-smg-comparison.png)

**Plasma Shot** has a churning core, crackling arcs and a tapered trail that breaks into glowing droplets. **Core Size (px)** ranges from 3 to 10 (default 6). **Spark Speed** controls backward spark drift in Full quality (0–400 px/s, default 200). Move the projectile anchor in gameplay and set its facing with `Direction`. Simplified keeps the core, streak and pulsing glow. Each cycle lasts 0.8 s by default. Enable looping in the Effect Library or choose **Plasma Shot** in the Demo to see it in flight. [Animation](docs/media/plasma-shot.gif) · [Frame comparison](docs/media/plasma-shot-comparison.png)

**Rocket** has a flickering jet, a rolling smoke trail and falling sparks. **Wake Speed** controls backward drift in Full quality (0–300 px/s, default 120). Move the anchor to fly the rocket and set its facing with `Direction`. Fire, steel, paint and smoke have separate palettes. Simplified keeps the body, jet and glow. Each cycle lasts 1.2 s by default. Enable looping in the Effect Library for a continuous preview. In the Demo, choose **Rocket** for flight or **Rocket Launcher** for the full action from launch to explosion. [Animation](docs/media/rocket.gif) · [Frame comparison](docs/media/rocket-comparison.png)

**EMP Blast** charges at ground level and discharges at 0.42 s. Scanlines roll across the expanding blue dome before it strobes and breaks into falling pixels. Choose **EMP Blast** in the Demo to see the smoke and far floor rim behind the actor, with the translucent dome and arcs in front. In the Effect Library under **Sci-Fi**, adjust **Radius (px)** from 16 to 56 (default 56) and **Fringe Color** for the split edge. Simplified keeps the charge, shock ring, dome, scanlines and flashes. All qualities last 3.2 s at default speed. [Animation](docs/media/emp-blast.gif) · [Frame comparison](docs/media/emp-blast-comparison.png)

**Energy Core** sends out two shock rings per 2.4 s cycle. Arcs jump from the core to the steel cage and scatter sparks. Enable looping under **Sci-Fi** in the Effect Library and tune the core and steel palettes independently. Choose **Energy Core** in the Demo to see the two tilted orbits and cage pass behind and in front of the actor. Simplified keeps the cage, pulsing core, orbits and shock rings. [Animation](docs/media/energy-core.gif) · [Frame comparison](docs/media/energy-core-comparison.png)

**Force Field** takes two hits per 2.4 s cycle. The first tracer sends cracks across the curved hex plates. A lighter shot hits lower down and sends out a smaller ripple. In the Effect Library under **Sci-Fi**, adjust the radius (24–62 px, default 44) and the shield and spark palettes. Choose **Force Field** in the Demo to see both recoils and the shell and ground ring around the actor. Simplified keeps the shield, tracers, ripples and flashes. [Animation](docs/media/force-field.gif) · [Frame comparison](docs/media/force-field-comparison.png)

**Glitch** runs for 2.4 seconds. A scan bar sweeps over the actor as three bursts split red and cyan silhouettes and displace rows of pixels. Simplified keeps the split, row shifts, scan and flashes. Preview the stock dummy in **Effect Library > Sci-Fi > Glitch** or choose **Glitch** in the Demo to see the actor twitch with each burst. [Animation](docs/media/glitch.gif) · [Frame comparison](docs/media/glitch-comparison.png)

At runtime, bind the actor’s `SpriteRenderer` with **Simple** draw mode and **Read/Write** enabled on its texture. Glitch temporarily replaces the sprite and restores it on completion or stop. An unbound effect has no body to draw. Unreadable textures, sprites outside the canvas and Off quality leave the original actor visible. The game controls the poses.

```csharp
player.Play(PixelFxLibrary.Glitch, context: new PixelFxContext
{
    Binding = new PixelFxActorBinding(actor, PixelFxLayer.Upper)
});
```

**Hologram** projects a rotating wireframe crystal above a floor emitter. A scan bar sweeps up twice during the four-second loop, with three brief bursts of flicker and displaced rows. In **Effect Library > Sci-Fi > Hologram**, adjust the projection with **Palette**, the base with **Steel Palette** and the fringe on torn rows with **Split Color**. Simplified omits the rising bits inside the cone. Choose **Hologram** in the Demo to check placement against the actor. [Animation](docs/media/hologram.gif) · [Frame comparison](docs/media/hologram-comparison.png)

**Jetpack** runs for two seconds. Shock diamonds pulse inside twin plumes as detached fire puffs cool into smoke. In **Effect Library > Sci-Fi > Jetpack**, use **Flame Length (px)** to adjust the plumes from 12 to 36 pixels (default 26). **Palette** controls the flames and **Steel Palette** colors the pack. Simplified keeps the plumes, diamonds and glow while skipping puffs, smoke, sparks and embers. Choose **Jetpack** in the Demo to check the fit on the actor’s torso. [Animation](docs/media/jetpack.gif) · [Frame comparison](docs/media/jetpack-comparison.png)

**Laser Grid** runs for three seconds. Three horizontal beams slide up and down the posts while two diagonal beams sweep across the floor, leaving fading scorch marks. Crossings flare and the beams light up dust in the haze. In **Effect Library > Sci-Fi > Laser Grid**, adjust the beams with **Palette** and the posts with **Steel Palette**. Simplified keeps the beams, flashes and scorch marks while skipping haze, dust, smoke and sparks. Choose **Laser Grid** in the Demo to check alignment with the actor’s feet. [Animation](docs/media/laser-grid.gif) · [Frame comparison](docs/media/laser-grid-comparison.png)

**Scanner** locks onto the actor for a 3.2-second cycle. A line sweeps from head to toe, leaving a green outline that fades as the counter switches to `OK` and the brackets release. Simplified skips the particles along the outline. Preview the stock dummy in **Effect Library > Sci-Fi > Scanner** or choose **Scanner** in the Demo to see the pose changes. [Animation](docs/media/scanner.gif) · [Frame comparison](docs/media/scanner-comparison.png)

At runtime, play `PixelFxLibrary.Scanner` with `new PixelFxActorBinding(actor, PixelFxLayer.Upper)`. Use a **Simple** `SpriteRenderer` with **Read/Write** enabled on its texture. The overlay anchors at the feet and keeps the actor visible. It skips the scan if the actor is missing, its mask is unreadable or the sprite extends outside the canvas.

**Teleporter Pad** runs for 2.4 seconds. Rings rise from the platform, passing behind the actor on the far side and in front on the near side. In **Effect Library > Sci-Fi > Teleporter Pad**, adjust the light with **Palette** and the base with **Steel Palette**. Bind the actor with `PixelFxLayer.Middle` to split the rings at the default foot anchor. Simplified keeps the pad, column, rings and pulsing lights while skipping streaks and particles. Choose **Teleporter Pad** in the Demo to see the actor inside the rings. [Animation](docs/media/teleporter-pad.gif) · [Actor layers](docs/media/teleporter-pad-layered.png) · [Frame comparison](docs/media/teleporter-pad-comparison.png)

**Tractor Beam** runs for 3 seconds. A hovering pod lifts rocks from the floor. The rocks spiral behind and in front of the actor as they rise. Choose **Tractor Beam** in the Demo to see the layers. In **Effect Library > Sci-Fi > Tractor Beam**, edit the beam, hull and rocks with **Palette**, **Hull Palette** and **Stone Palette**. Bind the actor with `PixelFxLayer.Middle` at the default foot anchor. Simplified keeps the pod, cone, rising rings, rocks and lens flashes while skipping dust, grit, trails and motes. [Animation](docs/media/tractor-beam.gif) · [Actor layers](docs/media/tractor-beam-layered.png) · [Frame comparison](docs/media/tractor-beam-comparison.png)

**Warp In** runs for 3 seconds. A falling beam reveals the actor from head to toe. Each row cools from white to the sprite’s colors. At normal speed the original sprite returns on frame 55 as the rings and sparks fade. Choose **Warp In** in the Demo or adjust **Beam Half Width** (15 px by default) under **Effect Library > Sci-Fi > Warp In**. Bind the actor with `PixelFxLayer.Middle` at the feet. The reveal requires a Simple `SpriteRenderer` with a readable texture. Without a usable mask, the beam and rings still play. Simplified keeps the scan, reveal and split rings. [Animation](docs/media/warp-in.gif) · [Actor layers](docs/media/warp-in-layered.png) · [Frame comparison](docs/media/warp-in-comparison.png)

**Warp Out** lasts 2.6 seconds. As the ring closes around the feet, the actor flashes white and dissolves from head to toe into pixels that rise with the beam. Choose **Warp Out** in the Demo or preview it in **Effect Library > Sci-Fi > Warp Out**. Bind a Simple `SpriteRenderer` with a readable texture at the feet using `PixelFxLayer.Middle` for the pixel breakup. Simplified keeps the breakup and skips decorative particles and trails. Stopping or finishing restores the original sprite’s visibility. To remove the actor from play, hide or recycle it in the game’s completion handler. [Animation](docs/media/warp-out.gif) · [Actor layers](docs/media/warp-out-layered.png) · [Frame comparison](docs/media/warp-out-comparison.png)

**Black Hole** runs for 4 seconds. The far side of the disk bends over the dark core. Rocks spiral inward, stretch into streaks and flash as they reach the photon ring. Select **Black Hole** in the Demo or edit the disk and debris with **Palette** and **Stone Palette** under **Effect Library > Shadow > Black Hole**. Bind `PixelFxLayer.Middle` at the feet to place the ground and hole glows behind the actor and the disk and debris in front. Simplified keeps the dark core, rotating disk and two pulses per loop. [Animation](docs/media/black-hole.gif) · [Actor layers](docs/media/black-hole-layered.png) · [Frame comparison](docs/media/black-hole-comparison.png)

**Curse** lasts 3.4 seconds. A skull stamps down above the actor, its eyes ignite and a violet wave travels from head to feet before the skull shatters. Select **Curse** in the Demo or adjust the flames and bones with **Palette** and **Bone Palette** under **Effect Library > Shadow > Curse**. Bind `PixelFxLayer.Middle` at the feet to put smoke behind the actor and the skull and fragments in front. The tint and outline require a `SpriteRenderer` in Simple mode with a readable texture. Simplified keeps the skull, eye fire, tint and flashes and skips decorative particles. [Animation](docs/media/curse.gif) · [Actor layers](docs/media/curse-layered.png) · [Frame comparison](docs/media/curse-comparison.png)

**Dark Explosion** lasts 3.8 seconds. Motes spiral inward and a black star spreads across a violet flash. The shock wave flattens against the ground. The burning sphere collapses into a final glint and leaves a column of smoke. Select **Dark Explosion** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to place the far arc and smoke behind the actor and the near arc, sphere and shards in front. Simplified keeps the charge, star, sphere, shock rings and flashes. [Animation](docs/media/dark-explosion.gif) · [Actor layers](docs/media/dark-explosion-layered.png) · [Frame comparison](docs/media/dark-explosion-comparison.png)

**Eclipse** runs on a 4-second cycle. Stars twinkle as 30 curved streamers grow and recede around the moon. A diamond bead pulses twice along the upper right rim. Search for **Eclipse** in the **Effect Library** and adjust the moon and violet glow with **Palette**, or the corona and bead with **Pearl Palette**. The pivot is the center of the moon. The Demo places the actor 20 pixels to its left so you can see the stars behind the actor and the moon in front with `PixelFxLayer.Middle`. Simplified keeps the moon, inner corona, outer glow and bead and skips the stars and long streamers. [Animation](docs/media/eclipse.gif) · [Actor layers](docs/media/eclipse-layered.png) · [Frame comparison](docs/media/eclipse-comparison.png)

**Grasping Hands** lasts 3.1 seconds. Four hands rise from a dark pool, clench with a flash and spread their fingers as they sink. Falling ink ripples the pool or leaves spots on the ground. Select **Grasping Hands** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to put the pool and taller arms behind the actor and the nearer hands and ink splashes in front. Simplified keeps the pool, four hands, grasp rings and flashes. [Animation](docs/media/grasping-hands.gif) · [Actor layers](docs/media/grasping-hands-layered.png) · [Frame comparison](docs/media/grasping-hands-comparison.png)

**XP Orb** A glowing orb races along a figure eight. Its comet tail tapers along the path and a pool of light follows it across the floor. [Animation](docs/media/xp-orb.gif) · [Quality modes](docs/media/xp-orb-quality.png) · [Frame comparison](docs/media/xp-orb-comparison.png)

**Power Star** A beveled star rocks and swells to two beats. Alternating rays turn behind it as sparks spin off all five points. [Animation](docs/media/power-star.gif) · [Quality modes](docs/media/power-star-quality.png) · [Frame comparison](docs/media/power-star-comparison.png)

**Potion** A glass flask rocks above a pool of light. Bubbles pop in the swaying brew and wisps curl up from the cork. [Animation](docs/media/potion.gif) · [Quality modes](docs/media/potion-quality.png) · [Frame comparison](docs/media/potion-comparison.png)

**Loot Beam** A pillar of light rises from a fallen sword. Two rings travel across the floor and glints run up the column and along the blade. [Animation](docs/media/loot-beam.gif) · [Quality modes](docs/media/loot-beam-quality.png) · [Frame comparison](docs/media/loot-beam-comparison.png)

**Key Glint** A reflection runs down a rocking silver key. The tip flashes and scatters sparks that fall to the floor. [Animation](docs/media/key-glint.gif) · [Quality modes](docs/media/key-glint-quality.png) · [Frame comparison](docs/media/key-glint-comparison.png)

**Heart Pickup** A glossy heart beats twice and sends out a thin ring of light. Small hearts drift up behind the actor. [Animation](docs/media/heart-pickup.gif) · [Quality modes](docs/media/heart-pickup-quality.png) · [Frame comparison](docs/media/heart-pickup-comparison.png)

**Gem Spin** A brilliant-cut ruby catches light on its rotating facets and casts moving highlights across the floor. [Animation](docs/media/gem-spin.gif) · [Quality modes](docs/media/gem-spin-quality.png) · [Frame comparison](docs/media/gem-spin-comparison.png)

**Crystal Shard** Light runs up four cracks in a swaying amber shard and breaks into embers. Three splinters pass behind and in front of the actor. [Animation](docs/media/crystal-shard.gif) · [Quality modes](docs/media/crystal-shard-quality.png) · [Frame comparison](docs/media/crystal-shard-comparison.png)

**Collect Burst** A white cross and two expanding rings mark collection. Curved trails slow down and wink out as small motes rise. [Animation](docs/media/collect-burst.gif) · [Quality modes](docs/media/collect-burst-quality.png) · [Frame comparison](docs/media/collect-burst-comparison.png)

**Coin Spin** A hovering coin turns through a sweeping glint, revealing the raised face and reeded rim as the shadow narrows. [Animation](docs/media/coin-spin.gif) · [Quality modes](docs/media/coin-spin-quality.png) · [Frame comparison](docs/media/coin-spin-comparison.png)

**Chest Open** The lid springs open and the coins and gems bounce, settle and disappear from the outside in. Adjust the coin count, gold and wood ramps. [Animation](docs/media/chest-open.gif) · [Quality modes](docs/media/chest-open-quality.png) · [Frame comparison](docs/media/chest-open-comparison.png)

**Vine Whip** A thorny vine coils and lashes forward, scattering sap and leaves before retracting. Aim the whip and tint the vine, thorns and soil separately. [Animation](docs/media/vine-whip.gif) · [Quality modes](docs/media/vine-whip-quality.png) · [Frame comparison](docs/media/vine-whip-comparison.png)

**Toxic Puddle** Oil slides over glowing veins. Bubbles stretch and pop into ripples and vapour. Pool half-width and sheen colors are adjustable. [Animation](docs/media/toxic-puddle.gif) · [Quality modes](docs/media/toxic-puddle-quality.png) · [Frame comparison](docs/media/toxic-puddle-comparison.png)

**Tornado** Wind bands carry leaves and stones up a bending funnel. Two lightning pulses illuminate the crown each loop. Height is adjustable. [Animation](docs/media/tornado.gif) · [Quality modes](docs/media/tornado-quality.png) · [Frame comparison](docs/media/tornado-comparison.png)

**Thorns** Hooked thorns rise along a glowing seam, unfold leaves and sink. The wave supports directional aiming and an adjustable count. [Animation](docs/media/thorns.gif) · [Quality modes](docs/media/thorns-quality.png) · [Frame comparison](docs/media/thorns-comparison.png)

**Spore Burst** A spotted mushroom swells, flashes beneath the cap and releases a cloud of drifting spores. Spores, cap and stem have separate palettes. [Animation](docs/media/spore-burst.gif) · [Quality modes](docs/media/spore-burst-quality.png) · [Frame comparison](docs/media/spore-burst-comparison.png)

**Root Snare** Five roots curl around the legs, tighten, sprout leaves and burst into bark. Roots and leaves have separate palettes. [Animation](docs/media/root-snare.gif) · [Quality modes](docs/media/root-snare-quality.png) · [Frame comparison](docs/media/root-snare-comparison.png)

**Quake** Three shocks drive a glowing rift outward, lifting slabs before they settle. Reach, stone and glow colors are adjustable. [Animation](docs/media/quake.gif) · [Quality modes](docs/media/quake-quality.png) · [Frame comparison](docs/media/quake-comparison.png)

**Poison Cloud** Three sheets of gas roll along the ground as twisting plumes rise. Spread controls the width of the cloud. [Animation](docs/media/poison-cloud.gif) · [Quality modes](docs/media/poison-cloud-quality.png) · [Frame comparison](docs/media/poison-cloud-comparison.png)

**Leaf Storm** Three leaf palettes spiral around the actor. The leaves flash as they turn, with separate depth for the wind and ground dust. [Animation](docs/media/leaf-storm.gif) · [Quality modes](docs/media/leaf-storm-quality.png) · [Frame comparison](docs/media/leaf-storm-comparison.png)

**Healing Bloom** A sprout opens six petals around a golden heart. They lift and turn as the stem wilts. Stem, petals and heart have separate palettes. [Animation](docs/media/healing-bloom.gif) · [Quality modes](docs/media/healing-bloom-quality.png) · [Frame comparison](docs/media/healing-bloom-comparison.png)

**Earth Spike** A central spike and two shards erupt from glowing cracks, split along their ridges and crumble from the top. Height, stone colors and glow colors are adjustable. [Animation](docs/media/earth-spike.gif) · [Quality modes](docs/media/earth-spike-quality.png) · [Frame comparison](docs/media/earth-spike-comparison.png)

**Boulder** A mossy boulder spins through an arc and breaks into bouncing chunks and gravel. A shock ring spreads over the ground. Changing the radius also changes where the boulder lands. [Animation](docs/media/boulder.gif) · [Quality modes](docs/media/boulder-quality.png) · [Frame comparison](docs/media/boulder-comparison.png)

**Acid Splash** A falling drop throws up a crown of acid. The splatter leaves scorch marks as the pool boils away and exposes an etched pit. [Animation](docs/media/acid-splash.gif) · [Quality modes](docs/media/acid-splash-quality.png) · [Frame comparison](docs/media/acid-splash-comparison.png)

**Wisp** The wisp follows a figure eight and looks where it flies. Three flames bend with its motion and the floor brightens as it dips. Hover height is adjustable. [Animation](docs/media/wisp.gif) · [Quality modes](docs/media/wisp-quality.png) · [Frame comparison](docs/media/wisp-comparison.png)

**Snake** Waves travel down the diamond-patterned body to the tail. The snake flicks its forked tongue and stirs up dust as each hump settles. [Animation](docs/media/snake.gif) · [Quality modes](docs/media/snake-quality.png) · [Frame comparison](docs/media/snake-comparison.png)

**Slime** The slime stretches a thin thread as it jumps. It flattens on landing and the scattered drops creep back into the puddle. Hop height is adjustable. [Animation](docs/media/slime.gif) · [Quality modes](docs/media/slime-quality.png) · [Frame comparison](docs/media/slime-comparison.png)

**Jellyfish** A translucent jellyfish pulses twice per loop. Nine tentacles and four frilled arms trail the glowing bell. [Animation](docs/media/jellyfish.gif) · [Quality modes](docs/media/jellyfish-quality.png) · [Frame comparison](docs/media/jellyfish-comparison.png)

**Ghost** A ghost glances around as its translucent hem trails behind it. The shadow and cold light respond to its hover height. [Animation](docs/media/ghost.gif) · [Quality modes](docs/media/ghost-quality.png) · [Frame comparison](docs/media/ghost-comparison.png)

**Frog** The frog inflates its throat, crouches and springs up to catch a fly. Its body rebounds as dust rolls away from the landing. [Animation](docs/media/frog.gif) · [Quality modes](docs/media/frog-quality.png) · [Frame comparison](docs/media/frog-comparison.png)

**Flying Skull** A skull drifts in a figure eight, chatters its teeth and breathes fire. Adjust the hover height or switch off the ground shadow, warm light and bouncing sparks. [Animation](docs/media/flying-skull.gif) · [Quality modes](docs/media/flying-skull-quality.png) · [Frame comparison](docs/media/flying-skull-comparison.png)

**Fish School** Seven fish hold two rows in the current. One darts forward and falls back as bubbles rise from their mouths and bands of light pass over them. [Animation](docs/media/fish-school.gif) · [Quality modes](docs/media/fish-school-quality.png) · [Frame comparison](docs/media/fish-school-comparison.png)

**Eyeball** A floating eye darts between targets and blinks as its optic nerve sways behind. Adjust the hover height independently of the ground shadow. [Animation](docs/media/eyeball.gif) · [Quality modes](docs/media/eyeball-quality.png) · [Frame comparison](docs/media/eyeball-comparison.png)

**Butterfly** Blue wings fold and open around golden eyespots. Two bursts of wingbeats alternate with glides and leave a trail of drifting dust. [Animation](docs/media/butterfly.gif) · [Quality modes](docs/media/butterfly-quality.png) · [Frame comparison](docs/media/butterfly-comparison.png)

**Bird** The songbird beats its wings four times and settles into a glide. Its tail fans out as a loose feather drifts down. [Animation](docs/media/bird.gif) · [Quality modes](docs/media/bird-quality.png) · [Frame comparison](docs/media/bird-comparison.png)

**Bat** A bat flies a figure eight with four wing poses and two trails of red light. The body and eyes have independent palettes. [Animation](docs/media/bat.gif) · [Quality modes](docs/media/bat-quality.png) · [Frame comparison](docs/media/bat-comparison.png)

**Time Stop** The clock slows until its orbiting lights and ripples hang still. Its face drains to grey, cracks and bursts into bouncing fragments. [Animation](docs/media/time-stop.gif) · [Quality modes](docs/media/time-stop-quality.png) · [Frame comparison](docs/media/time-stop-comparison.png)

**Star Fall** Eleven stars streak diagonally across the sky. Each impact leaves a spreading ring and a fading mark on the ground. [Animation](docs/media/star-fall.gif) · [Quality modes](docs/media/star-fall-quality.png) · [Frame comparison](docs/media/star-fall-comparison.png)

**Rune Circle** Twelve glyphs orbit a counter-rotating square. Twin lights pass over the runes as motes rise from the floor. [Animation](docs/media/rune-circle.gif) · [Quality modes](docs/media/rune-circle-quality.png) · [Frame comparison](docs/media/rune-circle-comparison.png)

**Portal** Two highlights chase around the wobbling rim while sparks spiral inward. Independent radii change the opening while keeping the base near the ground. [Animation](docs/media/portal.gif) · [Quality modes](docs/media/portal-quality.png) · [Frame comparison](docs/media/portal-comparison.png)

**Mana Burst** A white core releases two rings and nine floating sigils. Each brightens just before breaking into a small flare and sparks. [Animation](docs/media/mana-burst.gif) · [Quality modes](docs/media/mana-burst-quality.png) · [Frame comparison](docs/media/mana-burst-comparison.png)

**Blink Out** The caster flashes white and narrows to a line before bursting into sparks. A violet afterimage fades behind the expanding ring. [Animation](docs/media/blink-out.gif) · [Quality modes](docs/media/blink-out-quality.png) · [Frame comparison](docs/media/blink-out-comparison.png)

**Blink In** Spiralling fragments gather into a line that opens into the caster’s silhouette. A ring spreads at the feet as the white outline fades. [Animation](docs/media/blink-in.gif) · [Quality modes](docs/media/blink-in-quality.png) · [Frame comparison](docs/media/blink-in-comparison.png)

**Arcane Orb** Four spiral arms turn inside a floating violet orb. Five beads trail light around two tilted rings. [Animation](docs/media/arcane-orb.gif) · [Quality modes](docs/media/arcane-orb-quality.png) · [Frame comparison](docs/media/arcane-orb-comparison.png)

**Arcane Missiles** Five bolts fan out on twisting ribbons and accelerate toward a pulsing reticle. Each hit lights the floor and sends a ring through a cross of white light. [Animation](docs/media/arcane-missiles.gif) · [Quality modes](docs/media/arcane-missiles-quality.png) · [Frame comparison](docs/media/arcane-missiles-comparison.png)

**Arcane Beam** Three strands wind around a pulsing white beam. Rings expand at the tip as sparks fall back through rising violet vapour. [Animation](docs/media/arcane-beam.gif) · [Quality modes](docs/media/arcane-beam-quality.png) · [Frame comparison](docs/media/arcane-beam-comparison.png)

**Storm** Two strokes hit the same spot, lighting the rain and puddles. Sparks bounce through steam before lightning spreads along the base of the clouds. [Animation](docs/media/storm.gif) · [Quality modes](docs/media/storm-quality.png) · [Frame comparison](docs/media/storm-comparison.png)

**Snow** Distant snow fades in the air while foreground crystals spin in gusts, settle on the uneven snowbank and melt. [Animation](docs/media/snow.gif) · [Quality modes](docs/media/snow-quality.png) · [Frame comparison](docs/media/snow-comparison.png)

**Shooting Stars** Seven meteors cross the night sky. Two flare and break into fragments, leaving twisting trails. The sky and meteors have separate palettes. [Animation](docs/media/shooting-stars.gif) · [Quality modes](docs/media/shooting-stars-quality.png) · [Frame comparison](docs/media/shooting-stars-comparison.png)

**Rain** Four layers of slanted rain splash on wet ground and send pairs of ripples through puddles. Rain Density ranges from 0 to 2 and defaults to 1. [Animation](docs/media/rain.gif) · [Quality modes](docs/media/rain-quality.png) · [Frame comparison](docs/media/rain-comparison.png)

**God Rays** Six shafts of sunlight sway over pools of light. Dust on both sides of the actor lights up as it crosses a beam. [Animation](docs/media/god-rays.gif) · [Quality modes](docs/media/god-rays-quality.png) · [Frame comparison](docs/media/god-rays-comparison.png)

**Fog** Moonlit fog drifts in three layers. Two banks pass behind the actor while the nearest bank and faster wisps pass in front. [Animation](docs/media/fog.gif) · [Quality modes](docs/media/fog-quality.png) · [Frame comparison](docs/media/fog-comparison.png)

**Fireflies** Thirty-two fireflies pulse independently. Nearby insects beat their wings and leave short trails, lighting the tips of both rows of grass. [Animation](docs/media/fireflies.gif) · [Quality modes](docs/media/fireflies-quality.png) · [Frame comparison](docs/media/fireflies-comparison.png)

**Falling Leaves** Beech, maple and willow leaves swing in the breeze, turn to reveal their pale backs and fade after landing. Edit the orange, red and gold ramps separately. [Animation](docs/media/falling-leaves.gif) · [Quality modes](docs/media/falling-leaves-quality.png) · [Frame comparison](docs/media/falling-leaves-comparison.png)

**Clouds** Three decks of clouds drift across the moon at different speeds. Their upper edges and inner lobes catch the moonlight. [Animation](docs/media/clouds.gif) · [Quality modes](docs/media/clouds-quality.png) · [Frame comparison](docs/media/clouds-comparison.png)

**Cherry Blossoms** Pink petals tumble in the breeze, flash as they turn and shrink after landing. Whole five-petal blossoms spin in the foreground. [Animation](docs/media/cherry-blossoms.gif) · [Quality modes](docs/media/cherry-blossoms-quality.png) · [Frame comparison](docs/media/cherry-blossoms-comparison.png)

**Blizzard** Gusts drive three depths of snow across a bank. Spindrift skims the crest behind the actor while long streaks blow across the foreground. [Animation](docs/media/blizzard.gif) · [Quality modes](docs/media/blizzard-quality.png) · [Frame comparison](docs/media/blizzard-comparison.png)

**Aurora** Three aurora curtains fold across a star field. The lower hems and upper rays have separate seven-color palettes. [Animation](docs/media/aurora.gif) · [Quality modes](docs/media/aurora-quality.png) · [Frame comparison](docs/media/aurora-comparison.png)

**Whirlpool** Three spirals draw foam into a dark funnel with a lit rim. The Demo places the water beneath the actor. [Animation](docs/media/whirlpool.gif) · [Quality modes](docs/media/whirlpool-quality.png) · [Frame comparison](docs/media/whirlpool-comparison.png)

**Wave Crash** A wave steepens and curls before its lip crashes into the water. Foam surges ahead of the impact and thins into lace. [Animation](docs/media/wave-crash.gif) · [Quality modes](docs/media/wave-crash-quality.png) · [Frame comparison](docs/media/wave-crash-comparison.png)

**Waterfall** A sheet of water splits into strands below a rocky ledge, churning the pool into foam. Adjust height and half-width or hide the ledge. [Animation](docs/media/waterfall.gif) · [Quality modes](docs/media/waterfall-quality.png) · [Frame comparison](docs/media/waterfall-comparison.png)

**Water Orb** Three currents swirl in a translucent floating sphere. Drops gather underneath and leave ripples on landing. The radius is adjustable. [Animation](docs/media/water-orb.gif) · [Quality modes](docs/media/water-orb-quality.png) · [Frame comparison](docs/media/water-orb-comparison.png)

**Water Jet** A pressurized jet curves downward and breaks into beads and mist. Set the stream length in the library and supply the nozzle direction at playback. [Animation](docs/media/water-jet.gif) · [Quality modes](docs/media/water-jet-quality.png) · [Frame comparison](docs/media/water-jet-comparison.png)

**Splash** An optional stone hits the surface. Twelve tips tear from a hollow crown, a jet springs back and three air bubbles rise. [Animation](docs/media/splash.gif) · [Quality modes](docs/media/splash-quality.png) · [Frame comparison](docs/media/splash-comparison.png)

**Ripples** A bead rebounds every half second. Four sets of double crests spread across a pond lit by the combined slopes of the waves. [Animation](docs/media/ripples.gif) · [Quality modes](docs/media/ripples-quality.png) · [Frame comparison](docs/media/ripples-comparison.png)

**Rain Splash** Eight staggered drops throw up crowns and rebound jets. Interfering ripples displace a reflected lamp across the puddle. [Animation](docs/media/rain-splash.gif) · [Quality modes](docs/media/rain-splash-quality.png) · [Frame comparison](docs/media/rain-splash-comparison.png)

**Geyser** A pool sputters, erupts and collapses. A split foam head sheds drops that bounce on landing. Adjust the jet height in the library. [Animation](docs/media/geyser.gif) · [Quality modes](docs/media/geyser-quality.png) · [Frame comparison](docs/media/geyser-comparison.png)

**Fountain** A stone fountain sends twelve streams over the split rim. Beads follow the arcs and leave ripples where they land. [Animation](docs/media/fountain.gif) · [Quality modes](docs/media/fountain-quality.png) · [Frame comparison](docs/media/fountain-comparison.png)

**Drip** A bead falls from a wet stone tip into a puddle and rebounds into a second ripple. Hide the stone or change the height to alter the landing time. [Animation](docs/media/drip.gif) · [Quality modes](docs/media/drip-quality.png) · [Frame comparison](docs/media/drip-comparison.png)

**Bubbles** Bubbles rise from three vents, swell, dome at the surface and pop into ripples. The water and stones sit behind the actor, with bubbles in front. [Animation](docs/media/bubbles.gif) · [Quality modes](docs/media/bubbles-quality.png) · [Frame comparison](docs/media/bubbles-comparison.png)

**Quest Complete** A stitched banner unfurls, the title types on and a gold seal stamps a check before the ribbon rolls up. Edit the text, gold and ribbon colors separately. [Animation](docs/media/quest-complete.gif) · [Quality modes](docs/media/quest-complete-quality.png) · [Frame comparison](docs/media/quest-complete-comparison.png)

**Level Up** Golden bands climb around a sprite as an editable title lands letter by letter. Readable sprites add tint, rim light and motes. Gameplay controls the jump and camera shake. [Animation](docs/media/level-up.gif) · [Quality modes](docs/media/level-up-quality.png) · [Frame comparison](docs/media/level-up-comparison.png)

**Heart Lost** A crack runs from the notch to the tip. Both halves tumble away in opposite directions, leaving a fading socket. [Animation](docs/media/heart-lost.gif) · [Quality modes](docs/media/heart-lost-quality.png) · [Frame comparison](docs/media/heart-lost-comparison.png)

**Health Bar Hit** The ten-cell bar jolts, holds the lost segment in white, then drains it. Initial and final health fractions are editable. [Animation](docs/media/health-bar-hit.gif) · [Quality modes](docs/media/health-bar-hit-quality.png) · [Frame comparison](docs/media/health-bar-hit-comparison.png)

**Exclamation** A springing exclamation mark wobbles over a fixed head line with two sets of surprise ticks. Adjust its offset from the feet in a variant. Gameplay supplies the startled poses and landing dust. [Animation](docs/media/exclamation.gif) · [Quality modes](docs/media/exclamation-quality.png) · [Frame comparison](docs/media/exclamation-comparison.png)

**Damage Number** A signed value arcs out of the hit, squashes on landing, hops once and fades as it rises. Edit the displayed text in a variant. [Animation](docs/media/damage-number.gif) · [Quality modes](docs/media/damage-number-quality.png) · [Frame comparison](docs/media/damage-number-comparison.png)

**Crit Number** A critical value slams into a cooling starburst. The tag lands a beat later and a shine sweeps across the digits. Edit the value and tag separately. [Animation](docs/media/crit-number.gif) · [Quality modes](docs/media/crit-number-quality.png) · [Frame comparison](docs/media/crit-number-comparison.png)

**Countdown** Each beat lasts 0.62 s. The lit arc burns down and bursts into the start cue. Choose 1–3 beats, a custom word and separate color ramps. [Animation](docs/media/countdown.gif) · [Quality modes](docs/media/countdown-quality.png) · [Frame comparison](docs/media/countdown-comparison.png)

**Confetti** Two poppers fire in sequence. Paper flips and streamers curl as they fall in front of the actor, with smoke behind. [Animation](docs/media/confetti.gif) · [Quality modes](docs/media/confetti-quality.png) · [Frame comparison](docs/media/confetti-comparison.png)

**Combo Counter** Set the count and label. The lettering streaks in, flashes on impact, pulses and leaves as the timer drains. [Animation](docs/media/combo-counter.gif) · [Quality modes](docs/media/combo-counter-quality.png) · [Frame comparison](docs/media/combo-counter-comparison.png)

**Coin Collect** Coins arc into a counter one at a time. Set 1–12 coins and the starting total. The ground ring wraps around a bound actor. [Animation](docs/media/coin-collect.gif) · [Quality modes](docs/media/coin-collect-quality.png) · [Frame comparison](docs/media/coin-collect-comparison.png)

**Achievement** A medal pops onto a sliding panel and a shine crosses both lines. Title and Text support the original Latin glyphs, digits and selected punctuation. Medal and ribbon colors are independent. [Animation](docs/media/achievement.gif) · [Quality modes](docs/media/achievement-quality.png) · [Frame comparison](docs/media/achievement-comparison.png)

**Star Iris** A gold star spins shut and reverses on opening. The focus defaults to (160, 96). Frames 26–39 are opaque. [Animation](docs/media/star-iris.gif) · [Quality modes](docs/media/star-iris-quality.png) · [Frame comparison](docs/media/star-iris-comparison.png)

**Slash Wipe** A sweeping blade covers the view. A second slash shears it into two rotating halves. Blade and spark colors are independent. Frames 14–32 are opaque. [Animation](docs/media/slash-wipe.gif) · [Quality modes](docs/media/slash-wipe-quality.png) · [Frame comparison](docs/media/slash-wipe-comparison.png)

**Shatter Wipe** Glass bounces, fractures and tumbles away in depth order. Frames 31–48 are fully opaque. [Animation](docs/media/shatter-wipe.gif) · [Quality modes](docs/media/shatter-wipe-quality.png) · [Frame comparison](docs/media/shatter-wipe-comparison.png)

**Pixel Dissolve** Blocks of three sizes gather in patches, cool and collapse in a different order. Frames 26–35 are fully opaque. [Animation](docs/media/pixel-dissolve.gif) · [Quality modes](docs/media/pixel-dissolve-quality.png) · [Frame comparison](docs/media/pixel-dissolve-comparison.png)

**Iris** An iris closes on a warm spotlight and opens with a flash. Focus X and Focus Y use pixels from the top left and default to (160, 100). Frames 30–36 are opaque. [Animation](docs/media/iris.gif) · [Quality modes](docs/media/iris-quality.png) · [Frame comparison](docs/media/iris-comparison.png)

**Glitch Wipe** Bands freeze and jump at 18 Hz with split cyan and magenta edges. Frames 24–33 are opaque. Adjust Split Color independently. [Animation](docs/media/glitch-wipe.gif) · [Quality modes](docs/media/glitch-wipe-quality.png) · [Frame comparison](docs/media/glitch-wipe-comparison.png)

**Diamond Wipe** Faceted diamonds grow in a diagonal wave, cool and flash as they shrink. Frames 22–37 are fully opaque. [Animation](docs/media/diamond-wipe.gif) · [Quality modes](docs/media/diamond-wipe-quality.png) · [Frame comparison](docs/media/diamond-wipe-comparison.png)

**CRT Off** The picture collapses to a line and a dot before the refresh band sweeps down. Frames 17–31 are opaque. A faint band remains on frame 59 and clears at 2 seconds. [Animation](docs/media/crt-off.gif) · [Quality modes](docs/media/crt-off-quality.png) · [Frame comparison](docs/media/crt-off-comparison.png)

**Burn Away** Flames close from the edges. Heat spreads through charred cracks before a central burst opens the view. Frames 36–53 are fully opaque. [Animation](docs/media/burn-away.gif) · [Quality modes](docs/media/burn-away-quality.png) · [Frame comparison](docs/media/burn-away-comparison.png)

**Blinds** Twelve slats close over drifting dust. Frames 18–35 fully cover the view for a scene swap. Cover Color is independent of the light palette. [Animation](docs/media/blinds.gif) · [Quality modes](docs/media/blinds-quality.png) · [Frame comparison](docs/media/blinds-comparison.png)

**Stunned** Three stars and two birds circle the head twice in 2 s. Distant icons dim behind the actor and brighten as they pass in front. Bind Middle at the feet for an orbit based on the readable sprite width and top. Simplified keeps wing beats and the near flare without trails or twinkles. [Animation](docs/media/stunned.gif) · [Actor layers](docs/media/stunned-layered.png) · [Frame comparison](docs/media/stunned-comparison.png)

**Slowed** A glass clock ticks behind the actor every 0.6 s. The hand pulls back, overshoots and settles. Bind Middle at the feet of a readable sprite for a tinted overlay and trailing outline. Simplified skips the sinking drops and ground ripples. [Animation](docs/media/slowed.gif) · [Actor layers](docs/media/slowed-layered.png) · [Frame comparison](docs/media/slowed-comparison.png)

**Sleep** Three letters drift up over 2.4 s, grow in four steps and dissolve into motes. Use Upper with a foot anchor for foreground playback. Readable sprites add closed eyelids. Simplified retains the letters and breathing glow without motes or dotted trails. [Animation](docs/media/sleep.gif) · [Actor layers](docs/media/sleep-layered.png) · [Frame comparison](docs/media/sleep-comparison.png)

**Rage** Two beats shake the actor, pulse the anger mark and light up cracks underfoot. Bind Middle at the feet of a readable Simple sprite that fits the canvas. Only the shudders replace the sprite. Simplified skips heat ripples, steam, embers and grit. [Animation](docs/media/rage.gif) · [Actor layers](docs/media/rage-layered.png) · [Frame comparison](docs/media/rage-comparison.png)

**Poisoned** Green waves climb the swaying sprite every 0.8 s as veins spread and two sets of blisters alternate. Bind Middle at the feet of a readable Simple sprite that fits the canvas. Feet occlude the far arc of the pulse. Simplified omits sweat and flying droplets. [Animation](docs/media/poisoned.gif) · [Actor layers](docs/media/poisoned-layered.png) · [Frame comparison](docs/media/poisoned-comparison.png)

**Petrified** Stone covers the actor in 0.95 s. Cracks spread at 1.75 s and the statue shatters at 2.2 s. Bind Middle at the feet of a readable Simple sprite that fits the canvas. Simplified retains the flash and 18 large chunks. The source sprite returns on stop or completion. [Animation](docs/media/petrified.gif) · [Actor layers](docs/media/petrified-layered.png) · [Frame comparison](docs/media/petrified-comparison.png)

**Haste** Three fading silhouettes trail a right-facing runner. Bind Middle at the feet of a readable sprite to draw striped echoes behind and a bright rim in front. Speed lines cross both layers. Simplified omits the heel dust. [Animation](docs/media/haste.gif) · [Actor layers](docs/media/haste-layered.png) · [Frame comparison](docs/media/haste-comparison.png)

**Frozen** Fern frost creeps inward between shivers while snow collects and icicles drip. Bind Middle at the feet of a readable Simple sprite. If the mask is missing or too large, the original actor stays visible. Simplified keeps frost, shivers and icicles while skipping flakes, drops and breath. [Animation](docs/media/frozen.gif) · [Actor layers](docs/media/frozen-layered.png) · [Frame comparison](docs/media/frozen-comparison.png)

**Cursed** A violet stain climbs the sprite while four smoke trails curl in front and behind. A skull flickers overhead from 0.5 to 2.1 s. Bind Middle at the feet of a readable Simple sprite for the stain and burning eyes. Simplified omits the smoke, echoes and scanlines. [Animation](docs/media/cursed.gif) · [Actor layers](docs/media/cursed-layered.png) · [Frame comparison](docs/media/cursed-comparison.png)

**Confused** A spiral makes two turns in 2.4 s while three question marks pop up 0.8 s apart. Bind Middle at the feet for a glow behind the head. Eyes on readable sprites switch gaze every 0.4 s. Simplified skips burst rays and drifting glitter. [Animation](docs/media/confused.gif) · [Actor layers](docs/media/confused-layered.png) · [Frame comparison](docs/media/confused-comparison.png)

**Charmed** Two pulses send out heart rings twice per 2.4 s cycle. Bind Middle at the feet for hearts drifting behind and in front of the actor. A readable Simple sprite adds the eyes and blush. Simplified keeps the face, main heart and rings. [Animation](docs/media/charmed.gif) · [Actor layers](docs/media/charmed-layered.png) · [Frame comparison](docs/media/charmed-comparison.png)

**Burning** Each 1.2 s cycle flares twice at four spots on the body. Bind a readable Simple sprite with `PixelFxLayer.Middle` for smoke and floor light behind the actor and flames, scorch marks and sparks in front. The white silhouette gives way to an orange tint. Without a mask only the floor light remains. Simplified skips smoke and sparks. Edit fire, char and smoke colors separately in the Effect Library. [Animation](docs/media/burning.gif) · [Actor layers](docs/media/burning-layered.png) · [Frame comparison](docs/media/burning-comparison.png)

**Bleeding** plays one 2.4-second cycle per call. The actor flashes red at 0 and 1.2 seconds. Beads gather at three wounds, fall and leave splashes that darken at the feet. Click **Bleeding** in the Demo or search for it in the **Effect Library**. Save the palette, glow and speed in a variant. The seed changes the spray pattern. Bind a readable Simple sprite with `PixelFxLayer.Middle` to put the pool behind the feet and the tint, wounds and drops in front. Wounds track sprite changes and flips. Only the pool and its glow remain without a readable mask. Simplified skips the spray and splash droplets. The game controls poses, damage and how long to repeat the effect. [Animation](docs/media/bleeding.gif) · [Actor layers](docs/media/bleeding-layered.png) · [Frame comparison](docs/media/bleeding-comparison.png)

**Summon Rise** lasts 4.6 seconds. Runes light up on the ground, the floor cracks open at 1.05 seconds and a horned beast rises in two heaves. Its eyes flare at 2.3 seconds. The circle dims from 3.4 seconds and the beast dissolves from the feet up. Click **Summon Rise** in the Demo or search for it in the **Effect Library**. Adjust the rune, body, horn and stone palettes separately and save them in a variant. Bind `PixelFxLayer.Middle` at ground level to keep the circle and cracks behind the actor and the beast, eye flare and rubble in front. The renderer builds the beast without an actor mask. Simplified keeps the circle, beast and key flashes. The game controls actor spawning. [Animation](docs/media/summon-rise.gif) · [Actor layers](docs/media/summon-rise-layered.png) · [Frame comparison](docs/media/summon-rise-comparison.png)

**Spawn Portal** lasts 3.8 seconds. A violet slit opens into a vortex beneath the actor. After two puffs of smoke, a column of light erupts at 1 second and five wisps arc outward with smoke trails. The ring starts closing at 1.9 seconds and collapses into a white flash at 2.22 seconds. Click **Spawn Portal** in the Demo or search for it in the **Effect Library**. Adjust **Portal Half Width (px)** from 12 to 32 pixels (default 28) and save the width and palette in a variant. Bind `PixelFxLayer.Middle` at the feet to draw the vortex and far rim behind the actor and the near rim and column in front. Simplified keeps the vortex, shock rings, column and closing flash. The game controls when the actor appears. [Animation](docs/media/spawn-portal.gif) · [Actor layers](docs/media/spawn-portal-layered.png) · [Frame comparison](docs/media/spawn-portal-comparison.png)

**Soul Rise** lasts 3.2 seconds. The outline flashes and a pale copy of the actor lifts away at 0.35 seconds. Its legs taper into a swaying wisp as it rises and fades from the bottom up. The source stays visible. Click **Soul Rise** in the Demo or search for it in the **Effect Library**. Adjust **Rise Height (px)** from 8 to 72 pixels (default 50) and save the height and palette in a variant. Bind `PixelFxLayer.Middle` at the feet to put the floor glow and far arc behind the actor and the near arc and soul in front. The ghost needs a readable Simple sprite. Without a mask the floor ring still plays. Simplified keeps the ghost and wisp and skips stars and motes. The game controls the slump, dust cue and removal. [Animation](docs/media/soul-rise.gif) · [Actor layers](docs/media/soul-rise-layered.png) · [Frame comparison](docs/media/soul-rise-comparison.png)

**Shatter Death** lasts 3.3 seconds. Frost seals the actor at 0.50 seconds and cracks spread from the chest at 1.05 seconds. The source sprite hides at 1.40 seconds. On the next frame the shell breaks into pieces that retain the actor’s colors, bounce and melt. Click **Shatter Death** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to place frost and mist behind the actor and ice and shards in front. The shell requires a readable Simple sprite. An unavailable mask leaves the actor visible. Simplified keeps the shell and large fragments. Completion and stop release the sprite. The game controls the death pose and removal. [Animation](docs/media/shatter-death.gif) · [Actor layers](docs/media/shatter-death-layered.png) · [Frame comparison](docs/media/shatter-death-comparison.png)

**Respawn Beam** lasts 2.5 seconds. The beam lands at 0.32 seconds and a rising scan line reveals the actor from the feet up. The original sprite returns on frame 42. Click **Respawn Beam** in the Demo or search for it in the **Effect Library**. Adjust **Beam Half Width** (15 pixels by default) and the palette, then save a variant. Bind `PixelFxLayer.Middle` at the feet to draw the column behind the actor and the rings, scan line and sparks in front. The reveal requires a readable Simple sprite. If the mask is unavailable, the sprite stays visible and the beam still plays. The game controls the crouch, rise and respawn. [Animation](docs/media/respawn-beam.gif) · [Actor layers](docs/media/respawn-beam-layered.png) · [Frame comparison](docs/media/respawn-beam-comparison.png)

**Poof** lasts 1.6 seconds. A white flash and a ring give way to a burst of smoke. The puffs lift and shrink as the last stars wink out. Search for **Poof** in the **Effect Library** to adjust the smoke colors and **Star Palette** and save a variant. Click **Poof** in the Demo to see the layers. Bind `PixelFxLayer.Middle` at the feet to put floor light and dust behind the actor and smoke and stars in front. Simplified keeps the flash, ring and main cloud. The game decides when to hide the actor. [Animation](docs/media/poof.gif) · [Actor layers](docs/media/poof-layered.png) · [Frame comparison](docs/media/poof-comparison.png)

**Egg Hatch** lasts 3.1 seconds. The egg rocks three times as warm light leaks through widening cracks. The top bursts open at 1.98 seconds and the base crumbles later. Click **Egg Hatch** in the Demo or search for it in the **Effect Library**. Adjust the shell palette, **Glow Palette** and **Speckle Color** and save them in a variant. Bind `PixelFxLayer.Middle` at the feet to put the shadow, floor light and dust behind the actor and the shell, fragments and rays in front. Simplified keeps the rocking, cracks, rays and large shell pieces. The game spawns the hatchling. [Animation](docs/media/egg-hatch.gif) · [Actor layers](docs/media/egg-hatch-layered.png) · [Frame comparison](docs/media/egg-hatch-comparison.png)

**Dissolve Burn** takes over the sprite on frame zero. At 0.15 seconds the feet ignite. The fire climbs the body, leaving embers, ash and drifting smoke over a 3.6-second sequence. Click **Dissolve Burn** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to place the ground glow and smoke behind the actor and the burning body, flames and ash in front. Adjust **Ash Palette** in Full. Simplified keeps the burning edge and flames. Use a Simple SpriteRenderer with Read/Write enabled on the texture. Missing, unreadable or oversized sprites retain their original visibility. Stopping or finishing playback restores visibility. The game controls despawning. [Animation](docs/media/dissolve-burn.gif) · [Actor layers](docs/media/dissolve-burn-layered.png) · [Frame comparison](docs/media/dissolve-burn-comparison.png)

**Disintegrate** traces the actor’s outline, flashes white and scatters its pixels from head to toe over 3.4 seconds. Click **Disintegrate** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to split the floor ring around the actor. In Full, adjust **Wind Strength** and **Accent Palette** for the drifting fragments. Simplified keeps the outline, flash, peel and ring. Use a readable sprite with a Simple SpriteRenderer. Missing, unreadable or oversized sprites keep their original visibility. Playback restores visibility on stop or completion. The game handles despawning. [Animation](docs/media/disintegrate.gif) · [Actor layers](docs/media/disintegrate-layered.png) · [Frame comparison](docs/media/disintegrate-comparison.png)

**Coin Drop** throws seven spinning coins into the air. They flash on each bounce, settle and wink out one by one over three seconds. Click **Coin Drop** in the Demo or search for it in the **Effect Library**. Set **Coins** (1–10) and **Smoke Palette** and save them in a variant. Bind `PixelFxLayer.Middle` at the feet to put the floor glints and dust behind the actor and the coins and flashes in front. Simplified keeps the bounces and flashes and skips the smoke, dust and stars. The game handles loot and pickup. [Animation](docs/media/coin-drop.gif) · [Actor layers](docs/media/coin-drop-layered.png) · [Frame comparison](docs/media/coin-drop-comparison.png)

**Void Orb** loops every 3.2 seconds. Three spiral arms rotate around a dark core, and gravitational lensing stretches seven points of light into arcs. Two absorption pulses brighten the rim while the core stays dark. Click **Void Orb** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to put the vortex and arcs behind the actor and the orb and contracting rings in front. Simplified skips the rising dust, motes and streaks. [Animation](docs/media/void-orb.gif) · [Actor layers](docs/media/void-orb-layered.png) · [Frame comparison](docs/media/void-orb-comparison.png)

**Soul Drain** loops every 3.2 seconds. Four souls accelerate along curved paths into a black crystal. Each arrival lights the crystal and sends out a ring. Click **Soul Drain** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to put the 11 converging lines behind the actor and the souls, trails and crystal in front. Edit **Soul Palette** to recolor the souls independently. The seed controls the haze and streaks. Simplified skips the haze, streaks and orbiting motes while keeping the souls, trails and flashes. [Animation](docs/media/soul-drain.gif) · [Actor layers](docs/media/soul-drain-layered.png) · [Frame comparison](docs/media/soul-drain-comparison.png)

**Shadow Tendrils** lasts 3.2 seconds. Seven hooked tendrils lash out of an ink pool, writhe and sink back. Drops make ripples in the pool and leave splats outside it. Click **Shadow Tendrils** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to place the pool and four far tendrils behind the actor and the three near tendrils and ink drops in front. The seed changes the curves and timing. Simplified keeps the pool, tendrils, traveling pulses and splash flashes without smoke, droplets or decorative particles. [Animation](docs/media/shadow-tendrils.gif) · [Actor layers](docs/media/shadow-tendrils-layered.png) · [Frame comparison](docs/media/shadow-tendrils-comparison.png)

**Shadow Flames** loops every 2.4 seconds. Five tongues of fire rise from a dark core, with violet edges and pale flickering tips. Click **Shadow Flames** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to place the scorch mark, ground glow and smoke behind the actor and the flames and embers in front. The seed controls the smoke, detached tips and embers. Simplified skips these particles and keeps all four flame tones and the ground glow. [Animation](docs/media/shadow-flames.gif) · [Actor layers](docs/media/shadow-flames-layered.png) · [Frame comparison](docs/media/shadow-flames-comparison.png)

**Necro Skulls** loops every 3 seconds. Five skulls trail smoke around a cold flame, their eyes brightening as they come forward. Click **Necro Skulls** in the Demo or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the feet to place the far skulls and ground glow behind the actor and the flame and near skulls in front. Edit the flame and bone palettes separately. The seed controls the rising motes. Simplified keeps the five skulls, glowing eyes and flame and skips smoke trails and motes. [Animation](docs/media/necro-skulls.gif) · [Actor layers](docs/media/necro-skulls-layered.png) · [Frame comparison](docs/media/necro-skulls-comparison.png)

**Life Steal** lasts 2.2 seconds. Seven orbs burst from the target, hover and race back to the caster’s chest. Each trail shortens as the caster absorbs the orb. Click **Life Steal** in the Demo to see both actors or search for it in the **Effect Library**. Bind `PixelFxLayer.Middle` at the caster’s feet. The hit is fixed 104 pixels to the right and 24 pixels up. Give both actors the same sorting layer and order so the wound and stains sit behind them and the orbs pass in front. Enable Read/Write on the caster’s sprite texture for the tint and outline. Simplified keeps the orbs, trails, flashes and tint and skips drops, stains, sparks and embers. [Animation](docs/media/life-steal.gif) · [Actor layers](docs/media/life-steal-layered.png) · [Frame comparison](docs/media/life-steal-comparison.png)

**Hex Sigil** lasts 4.2 seconds. A glowing pen traces the outer circle and draws a seven-pointed star in one stroke. Seven glyphs light up in sequence. At 2.6 seconds the sigil flashes white, then breaks into fragments along the strokes. Select **Hex Sigil** in the Demo or search for it in the **Effect Library**. Change the seed to vary the glyph shapes. Bind `PixelFxLayer.Middle` at the feet to place smoke and glow behind the actor and the sigil and fragments in front. Simplified keeps the pen, strokes, glyphs, rings and flashes and skips decorative particles. [Animation](docs/media/hex-sigil.gif) · [Actor layers](docs/media/hex-sigil-layered.png) · [Frame comparison](docs/media/hex-sigil-comparison.png)

**Arrow Shot** releases the arrow at 0.56 s by default. It reaches the target at 0.8 s and sparks on the next frame. The game animates the archer. Set `Draw Duration` to match the release pose and adjust `Flight Speed`. Preview different ranges with `Target Distance` and enable `Secondary Target` for a second hit. At runtime the distance between `LaunchPoint` and `LandingPoint` sets flight time. The arrow draws in front of the archer and the spark in front of the target. Simplified keeps the arrow, glint and impact flash and skips wind streaks and debris. [Animation](docs/media/arrow-shot.gif) · [Frame comparison](docs/media/arrow-shot-comparison.png)

**Dash Strike** snapshots the attacker’s feet at the start. The slash begins at 0.16 s, 116 pixels forward. The critical hit follows at 0.22 s on a target 176 pixels ahead. Adjust `Radius (px)` for the blade arc and use `Palette`, `Spark Palette` and `Impact Palette` for the blade, sparks and critical hit. Supply the attacker in `Binding` and the target in `Hits[0].Binding` to sort both cues in front of both actors. The origin and direction determine placement. The Demo moves its own actor through the dash and hop back. Your game controls character motion. [Animation](docs/media/dash-strike.gif) · [Frame comparison](docs/media/dash-strike-comparison.png)

**Earth Stomp** cracks the floor under the target at 0.06 s. The spike strikes at 0.49 s. The default target is 112 pixels ahead of the caster. Pass the target’s `Middle` binding in `Binding` to put cracks, smoke and the rear shard behind the actor and the main spike and rubble in front. Set `follow: false` to lock the ground point at playback start. `Spike Height (px)` ranges from 24 to 80 and defaults to 62. `Palette` controls the rock colors and `Glow Palette` controls the light. Simplified keeps the cracks, spikes and flash and skips flying debris, sparks and smoke. [Layered animation](docs/media/earth-stomp.gif) · [Frame comparison](docs/media/earth-stomp-comparison.png)

**Ground Pound** lands at 0.62 s and sends shock waves in both directions. Bind the landing actor with `Middle` to draw the cracks and far dust arc behind the feet and the near arc, rocks and flash in front. For a vertical jump, set `follow: false` before takeoff to lock the landing point. `Palette` controls the impact colors and `Playback Speed` scales the full 3.82 s timeline. The Demo illustrates the jump and two target reactions. Your game handles character animation and hit detection. [Layered animation](docs/media/ground-pound.gif) · [Frame comparison](docs/media/ground-pound-comparison.png)

**Holy Smite** marks the target’s feet with a golden glint before a bolt descends and a shock wave spreads across the ground. The default target is 118 pixels ahead of the caster. Set `LandingPoint` to aim at a world point or bind the target with `Middle` to place the cracks, smoke and far wave behind the actor and the near wave and flash in front. The Demo shows the caster striking and the target changing color at 0.47 s, then restores the original color at 2.3 s. The game controls poses, tint and hit detection. [Layered animation](docs/media/holy-smite.gif) · [Frame comparison](docs/media/holy-smite-comparison.png)

**Ice Lance Throw** charges at the hand, trails frost in flight and scatters snowflakes on impact. The default cast lasts 0.8 s and the tip travels at 12.5 world units per second. Set `LaunchPoint` and `LandingPoint` to place the tip. Travel time follows distance, with zero distance skipping flight. All three stages draw in front of the actor. Tune the charge palette separately from the lance and snowflakes, adjust lance length and flake count, or enable `Secondary Target` to preview a half-strength hit. The game controls poses, frost tint and damage. [Animation](docs/media/ice-lance-throw.gif) · [Frame comparison](docs/media/ice-lance-throw-comparison.png)

**Lightning Call** lights a sigil under the target, strikes three times and leaves cooling cracks. The default target is 130 pixels ahead of the caster. Set `LandingPoint` to aim at a world point or bind the target with `Middle` to put the far sigil arc and cracks behind the actor and the near arc, bolts and sparks in front. Set `follow: false` to lock the strike point at cast time. The Demo uses 0.72 scale to fit the bolt, shows three reactions and restores the original tint at 2.5 s. The game controls poses, tint and hit detection. [Layered animation](docs/media/lightning-call.gif) · [Frame comparison](docs/media/lightning-call-comparison.png)

**Meteor Call** draws a circle at the caster’s feet. The meteor starts falling at 1.43 s and the hit cue fires at 2.05 s. It lands 170 pixels ahead by default. Set `LandingPoint` to aim elsewhere. Use `Middle` for both the caster’s `CastBinding` and the target’s `Binding` to wrap the circle and shockwave around their respective actors. The circle can follow the caster. The strike point stays fixed from the start, so the crater remains in place when the target moves. **Palette** colors the circle and **Impact Palette** colors the meteor and explosion. The Demo shows target tint and recovery. [Layered animation](docs/media/meteor-call.gif) · [Frame comparison](docs/media/meteor-call-comparison.png)

**Pistol Shots** fires at 0.14, 0.42 and 0.70 s. Each round travels for 0.12 s. The move starts at the shooter’s initial foot position and places the target 180 pixels ahead. Set `Binding` for the shooter and `Hits[0].Binding` for target sorting. The flash, tracer and hit spark stay above both actors. The shot distance stays fixed even if the target moves. **Palette** colors the muzzle and tracer, and **Impact Palette** colors the hit spark. The Demo shows recoil and hit reactions. [Animation](docs/media/pistol-shots.gif) · [Frame comparison](docs/media/pistol-shots-comparison.png)

**Rocket Launcher** fires at 0.60 s. The rocket accelerates for 0.56 s and explodes at 1.16 s. The default target is 200 pixels ahead. Use `CastBinding` for the shooter and a `Middle` target `Binding`. The move aligns to the target’s initial foot position and keeps the blast there if the target moves. The launch and rocket draw in front of both actors. The far shockwave passes behind the target and the near wave crosses its feet. **Palette** colors the launch and jet, and **Impact Palette** colors the blast. [Layered animation](docs/media/rocket-launcher.gif) · [Frame comparison](docs/media/rocket-launcher-comparison.png)

**Sword Combo** plays a slash, a crossing double cut and a heavy cleave over 2.975 seconds. Each new attack starts 10 pixels farther forward. Set `Binding` to the attacker and `Hits[0].Binding` to the target with `Middle` sorting. The canvas stays at the attacker’s initial feet. The first two cuts appear in front of both actors and the far half of the final shockwave passes behind the target. The Demo shows stepping and hit reactions with the target 118 pixels ahead. The game controls actor movement and hit detection. Tune each attack’s palette, the opening radius, the cleave width and spark density. [Layered animation](docs/media/sword-combo.gif) · [Frame comparison](docs/media/sword-combo-comparison.png)

**Zap Hit** strikes from the left at 0.05 s and leaves a branching burn that cools and fades. Use `Direction` to rotate the incoming arc around the hit point. Binding to a target centers the effect on its body. The Demo uses **Upper** to show the burn across the sprite. With **Middle**, the target hides the burn and smoke while the arc, flash and sparks remain in front. Simplified omits smoke and sparks. Playback lasts 0.9 seconds at default speed.

**Heavy Landing** dents the floor at the actor’s feet. Bouncing stones kick up dust as they land. With **Middle** sorting, each of the two dust rings passes behind the actor on its far side and covers the feet on its near side. Variants store **Stone Color**. Simplified keeps the dent, cracks, rings and flash. All qualities finish at 1.6 s. The game controls the landing pose, hit stop and camera shake.

**Impact Frame** lasts 0.3 s. Two frames of black lines on white invert for two frames, then the lines retreat for four frames. The ninth frame is transparent. Variants store both colors and **Burst Lines** (1–128, default 64). Use **Upper** to draw over the actor, centered on the actor or an explicit hit anchor. The 320 × 180 canvas stays upright. The game controls camera framing and scale. Full and Simplified render the same artwork.

**Freeze** climbs from the feet along the actor’s silhouette. The block shatters at 2.52 s and the effect ends at 4 s. **Middle** places floor frost and mist behind the actor and the block and shards in front. To see frost on the actor, bind a **Simple** `SpriteRenderer` and enable **Read/Write** on the sprite texture or atlas. Floor frost, the block and shattering still play without a readable mask. Simplified keeps the large panes and thaw while skipping decorative particles.

</details>

Drag with the left or middle mouse button to pan, scroll to zoom, and drag with the right mouse button or Alt + left mouse button to orbit. **Ortho / Persp** switches projection. **Front** resets the viewing angle and **Frame** centers and fits the actor and effect.

Drag a scene object from the Hierarchy or a prefab from the Project window into **Actor**. The preview scene uses a copy and supports sprite renderers, static and skinned meshes, and Spine SkeletonRenderer objects through the project's existing spine-unity runtime. Choose **Caster** or **Target** for Fireball Throw, Arrow Shot, Dash Strike, Earth Stomp, Ground Pound, Holy Smite, Ice Lance Throw, Lightning Call, Meteor Call, Pistol Shots, Rocket Launcher and Sword Combo. The character holds a static pose while the timeline controls the effect. Hit Flash recolors the silhouette of a readable sprite and keeps its impact accents on other renderers.

Use **Preview Transform** in the bottom settings panel to edit the effect's position, rotation and per-axis scale. Built-in effects start at the scene origin with the actor as a visual reference. Use **Reset** to restore zero position and rotation and a scale of `(1, 1, 1)`. Use **Frame** to fit the placed effect and actor.

Enable **Include Transform in Variant** before choosing **Save As Variant** or **Update Variant** to store the placement in that asset. Selecting the variant loads its saved placement. `PixelFxPlayer.Play(variant, context)` applies it relative to the playback anchor and direction. Clearing the checkbox and updating removes the saved placement. Fireball Throw transforms the full visual path around the cast origin and still uses the supplied distance for timing. Placement moves Hit Flash's impact accents while its silhouette stays aligned with the actor.

Click **Copy for AI** in the preview toolbar to copy the selected effect ID, asset path, unsaved settings, and preview state. Paste the text into Codex with your requested changes.

## Play from code

Built-in effects, project originals and variants all use `PixelFxVariant` assets. Select a card and click **Ping Asset** to locate its `.asset` in the Project window, then drag it into an Inspector field on a scene object or prefab. Built-in effects and originals read the C# defaults. Variants read their saved settings. Add a `PixelFxPlayer` and call `player.Play(effect, context)`. You can also play a definition by ID, for example `player.Play("original/storm-pulse")`.

```csharp
using PixelFx;
using UnityEngine;

public sealed class FireballExample : MonoBehaviour
{
    [SerializeField] private PixelFxPlayer player;
    [SerializeField] private PixelFxVariant fireball;

    public void Cast(Vector3 muzzle, Vector3 target, Vector3 splash)
    {
        PixelFxPlayback playback = player.Play(fireball, new PixelFxContext
        {
            Position = transform.position,
            LaunchPoint = muzzle,
            LandingPoint = target,
            Hits = new[] { new PixelFxHit(target), new PixelFxHit(splash, 0.5f) }
        });
        playback.Completed += result => Debug.Log(result.WasStopped ? "Stopped" : "Finished");
    }
}
```

Flight speed is in Unity units per effect second. Settings and target positions are copied when playback starts. Passing no hit list creates one full-strength impact at the landing point. Pass an empty list to omit impacts. `PixelFxPlayer.DefaultQuality` sets the global default and `PixelFxContext.Quality` overrides it per playback. **Full** draws all layers, **Simplified** omits decorative particles, and **Off** keeps timing and completion while allocating no render surfaces. Use `Stop()` on the returned handle to cancel playback.

### Actor-relative playback

Open **Tools > PixelFX > Open Demo**, enter Play Mode, and click **Layered Fireball**. The far arc passes behind caster A, the near arc passes in front, and the explosion follows target B's hit anchor in front of B.

Click **Ground Slam** in the same demo to see an impact at the actor's feet. Bind with `new PixelFxActorBinding(actor, PixelFxLayer.Middle, follow: false)` to snapshot the foot position, draw the cracks, dust column and far arc behind the actor, and draw the near arc and rocks in front.

Click **Hit Flash** to see the actor flash white and red with an outline. Bind the hit actor with `new PixelFxActorBinding(actor, PixelFxLayer.Upper, chestAnchor)`. The optional chest anchor places the impact accents. The silhouette follows the actor's current sprite and scale. Enable **Read/Write** on the sprite texture to draw the silhouette. The impact accents still play when the mask is unavailable. The Effect Library uses a built-in stand-in when **Actor** is empty.

Bind a character's `SpriteRenderer` with `PixelFxActorBinding`. Use `PixelFxContext.Binding` for a one-shot, `CastBinding` for the cast and each `PixelFxHit.Binding` for its impact. `Lower` defaults to the feet and draws behind the actor. `Middle` defaults to the body center and uses the effect's authored back and front passes. `Upper` defaults to the head and draws in front of the actor. Supply an anchor `Transform` to place a foreground impact at the body. Bindings follow the actor by default. Set `follow: false` to use the position at playback start. See the [authoring guide](docs/authoring.md#actor-relative-effect-layers).

## Editor and runtime performance

**Effect Library** requests visible tiles first. After scrolling pauses for 80 ms it processes up to two thumbnails per update. The 4 ms budget is soft because an individual simulation can take longer. It keeps up to 96 textures in memory and caches pixels under `Library/PixelFX/Thumbnails/`.

| Initial grid preparation | Previous | v1.0.0 |
| --- | ---: | ---: |
| Built-in, 244 entries, first open | 3,254 ms | 67 ms |
| Built-in, 244 entries, reopen | 1,876 ms | 3.31 ms |
| All, 1,000 entries, reopen | 7,564 ms | 2.71 ms |

Windows, Unity 2022.3.62f3 without graphics, Ryzen 5 5600, 16 GB RAM. The fixture had 244 built-ins and 756 synthetic variants. Timings cover window initialization through the first thumbnail requests, excluding IMGUI drawing, actor rendering and deferred loading. The two-column view requested 16 thumbnails including prefetch, about 1.13 MiB of raw pixels. All 16 came from disk on reopen.

**Runtime playback**

On Unity 2022.3.62f3 Windows editor in headless batch mode, Heavy Cleave averaged the following CPU work per 30 FPS effect sample. Texture submission measures the CPU call without a graphics device.

| Quality | Instances | Simulation and raster | Texture submission |
| --- | ---: | ---: | ---: |
| Full | 1 | 3.609 ms | 0.017 ms |
| Full | 10 | 34.530 ms | 0.159 ms |
| Full | 30 | 105.078 ms | 0.504 ms |
| Simplified | 1 | 2.854 ms | 0.012 ms |
| Simplified | 10 | 28.192 ms | 0.155 ms |
| Simplified | 30 | 80.382 ms | 0.422 ms |

The measured playback samples allocated 0 managed bytes after initialization. The editor command **Tools > PixelFX > Measure Quality (1, 10, 30)** repeats this benchmark.

## Migration progress

All **244 / 244** effects from `patch-gg/pixelfx@5294518` across 21 categories passed the repository’s migration checks. The 245th entry in the historical tests was a project original. See the [evidence, visual differences and follow-up checks](docs/migration.md#latest-checkpoint).

- [x] Runtime playback, library preview, serialized variants, and quality levels
- [x] Heavy Cleave and its standalone demo
- [x] Fireball Throw with spatial cast, travel, and multiple impacts
- [x] Reuse the upstream charge, projectile, and blast in Fireball Throw and compare all three stages
- [x] Port melee, impacts and chained moves
- [x] Port standalone projectiles
- [x] Port elemental and status effects, then environment, creatures, and UI, plus arcane, shadow, sci-fi, spawn, transitions and pickups
- [x] Support actor-relative Lower, Middle and Upper playback
- [x] Add reusable actor silhouette sampling, recolor and outline
- [ ] Add reusable action timing

## Authoring and license

Keep project originals under `Assets/PixelFX/Originals/`. Find each official effect by its ID under `Packages/com.pixelfx.unity/Runtime/Effects/`. For example, `moves/fireball-throw` maps to [Effects/moves/fireball-throw](Packages/com.pixelfx.unity/Runtime/Effects/moves/fireball-throw). Each effect keeps its drawing code, particles, dedicated stages, and helpers in its own folder. Shared playback, variants, and the registry live in `Core/`. Painter and texture code live in `Rendering/`.

Runtime and editor code are MIT licensed. Credits for the upstream recipes are included in the package's license and notices. [Authoring guide](docs/authoring.md) · [Codex skill](skills/pixelfx-unity/SKILL.md)
