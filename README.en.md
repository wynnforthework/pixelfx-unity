# PixelFX for Unity

[简体中文](README.md) · **English**

Procedural pixel art effects for Unity. The package includes Heavy Cleave, Claw Swipe, Dagger Flurry, Double Slash, Hammer Smash, Scythe Reap, Spear Sweep, Spin Slash, Sword Slash, Thrust, Uppercut, Whip Crack, Arrow, Bullet Tracer, Cannon Shot, Energy Disc, Signal Flare, Homing Missile, Laser Bolt, Magic Missile, Pistol Shot, Shotgun Blast, SMG Burst, Plasma Shot, Rocket, EMP Blast, Energy Core, Force Field, Glitch, Hologram, Jetpack, Laser Grid, Scanner, Teleporter Pad, Tractor Beam, Arrow Shot, Dash Strike, Earth Stomp, Ground Pound, Holy Smite, Ice Lance Throw, Lightning Call, Meteor Call, Pistol Shots, Rocket Launcher, Sword Combo, Hit Spark, Hit Flash, Parry, Blunt Hit, Bullet Impact, Ricochet, Shield Block, Ball Lightning, Chain Lightning, Charge Up, Electrified, Lightning Strike, Plasma Ball, Spark Arc, Storm Cloud, Tesla Coil, Thunderclap, Zap Hit, Heavy Landing, Impact Frame, Critical Hit, Ground Slam, Fireball, Fireball Throw, Spell Charge, Small Explosion, Big Explosion, Barrel Explosion, Dirt Explosion, Grenade, Smoke Bomb, Implosion, Plasma Explosion, Firework Burst, Firework Rocket, Cartoon POW, Nuke, Frost Nova, Ice Spikes, Ice Shatter, Ice Crystal, Snowflake Burst, Icicle Fall, Ice Lance, Frost Breath, Blizzard Vortex, Freeze, Magic Circle Cast, Fire Ring, Flame Pillar, Fire Tornado, Fire Breath, Flamethrower, Campfire, Brazier, Candle, Torch, Spirit Flame, Meteor, Divine Shield, Blessing, Halo, Heal, Healing Ring, Holy Pillar, Smite, Sunburst, Feather Burst, Resurrection, and the original Shuriken.

The sample project uses **Unity 2022.3.62f3**, which was used to verify installation, compilation, and editor preview.

## Effect previews

![](docs/media/heavy-cleave-unity-comparison.gif) 

| Heavy Cleave | Fireball Throw | Shuriken |
| --- | --- | --- |
| ![Heavy Cleave slash and ground impact](docs/media/heavy-cleave.gif) | ![Fireball charge, flight, and impact](docs/media/fireball-throw.gif) | ![Spinning Shuriken with a particle trail](docs/media/shuriken.gif) |

## Open the demo

Open the repository root in Unity and choose **Tools > PixelFX > Open Demo**. The menu imports the sample and offers **Update Demo Script** when the imported script differs from the package. After Unity compiles the script, open the menu again, enter Play Mode, and use the buttons to switch effects. The original **Open Heavy Cleave Demo** also remains available.

For an existing project, use **Window > Package Manager > + > Add package from git URL**, then enter:

```text
https://github.com/wynnforthework/pixelfx-unity.git?path=/Packages/com.pixelfx.unity#v0.1.0
```

For a local checkout, use **Add package from disk** and select `Packages/com.pixelfx.unity/package.json`. Open the demo from the Tools menu or import **PixelFX Demo** from the package's Samples tab.

## Preview and author variants

![Unity Effect Library with the effect grid, playback timeline, and parameter controls](docs/media/effect-library.png)

Open **Tools > PixelFX > Effect Library**. The dropdown beside the search box offers **All**, **Built-in** for upstream ports, **Variants** for saved variants, and **Originals** for effects authored in this package. Search the selected category by effect name, ID, category or variant name. Select a tile to play, pause, step or scrub its animation in Edit Mode. Tweaks affect the preview draft. **Save As Variant** creates an asset under `Assets`, switches to the **Variants** filter, and selects the new asset. **Update Variant** writes the draft back to the selected user asset and supports Undo. Distance, secondary target and quality are preview controls.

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

Drag with the left or middle mouse button to pan, scroll to zoom, and drag with the right mouse button or Alt + left mouse button to orbit. **Ortho / Persp** switches projection. **Front** resets the viewing angle and **Frame** centers and fits the actor and effect.

Drag a scene object from the Hierarchy or a prefab from the Project window into **Actor**. The preview scene uses a copy and supports sprite renderers, static and skinned meshes, and Spine SkeletonRenderer objects through the project's existing spine-unity runtime. Choose **Caster** or **Target** for Fireball Throw, Arrow Shot, Dash Strike, Earth Stomp, Ground Pound, Holy Smite, Ice Lance Throw, Lightning Call, Meteor Call, Pistol Shots, Rocket Launcher and Sword Combo. The character holds a static pose while the timeline controls the effect. Hit Flash recolors the silhouette of a readable sprite and keeps its impact accents on other renderers.

Use **Preview Transform** in the bottom settings panel to edit the effect's position, rotation and per-axis scale. Built-in effects start at the scene origin with the actor as a visual reference. Use **Reset** to restore zero position and rotation and a scale of `(1, 1, 1)`. Use **Frame** to fit the placed effect and actor.

Enable **Include Transform in Variant** before choosing **Save As Variant** or **Update Variant** to store the placement in that asset. Selecting the variant loads its saved placement. `PixelFxPlayer.Play(variant, context)` applies it relative to the playback anchor and direction. Clearing the checkbox and updating removes the saved placement. Fireball Throw transforms the full visual path around the cast origin and still uses the supplied distance for timing. Placement moves Hit Flash's impact accents while its silhouette stays aligned with the actor.

Click **Copy for AI** in the preview toolbar to copy the selected effect ID, asset path, unsaved settings, and preview state. Paste the text into Codex with your requested changes.

## Play from code

Built-in effects and user variants both use `PixelFxVariant` assets. Select a card and click **Ping Asset** to locate its `.asset` in the Project window, then drag it into an Inspector field on a scene object or prefab. Built-in assets read the C# library defaults. User variants read their saved settings. Add a `PixelFxPlayer` and call `player.Play(effect, context)` for either asset. Playback by effect ID is also supported.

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

## Migration progress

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

### Upstream checklist

The migration targets `patch-gg/pixelfx@5294518`. Heavy Cleave, Claw Swipe, Dagger Flurry, Double Slash, Hammer Smash, Scythe Reap, Spear Sweep, Spin Slash, Sword Slash, Thrust, Uppercut, Whip Crack, Arrow, Bullet Tracer, Cannon Shot, Energy Disc, Signal Flare, Homing Missile, Laser Bolt, Magic Missile, Pistol Shot, Shotgun Blast, SMG Burst, Plasma Shot, Rocket, EMP Blast, Energy Core, Force Field, Glitch, Hologram, Jetpack, Laser Grid, Scanner, Teleporter Pad, Tractor Beam, Arrow Shot, Dash Strike, Earth Stomp, Ground Pound, Holy Smite, Ice Lance Throw, Lightning Call, Meteor Call, Pistol Shots, Rocket Launcher, Sword Combo, Hit Spark, Hit Flash, Parry, Blunt Hit, Bullet Impact, Ricochet, Shield Block, Ball Lightning, Chain Lightning, Charge Up, Electrified, Lightning Strike, Plasma Ball, Spark Arc, Storm Cloud, Tesla Coil, Thunderclap, Zap Hit, Heavy Landing, Impact Frame, Critical Hit, Ground Slam, Spell Charge, Fireball, Small Explosion, Big Explosion, Barrel Explosion, Dirt Explosion, Grenade, Smoke Bomb, Implosion, Plasma Explosion, Firework Burst, Firework Rocket, Cartoon POW, Nuke, Frost Nova, Ice Spikes, Ice Shatter, Ice Crystal, Snowflake Burst, Icicle Fall, Ice Lance, Frost Breath, Blizzard Vortex, Freeze, Fireball Throw, Magic Circle Cast, Fire Ring, Flame Pillar, Fire Tornado, Fire Breath, Flamethrower, Campfire, Brazier, Candle, Torch, Spirit Flame, Meteor, Divine Shield, Blessing, Halo, Heal, Healing Ring, Holy Pillar, Smite, Sunburst, Feather Burst, and Resurrection passed the upstream visual comparison (**115 / 244** ≈ 47.1%). Shuriken is original. [Migration TODO and resume steps](docs/migration.md#resume-here) · [Claw Swipe animation](docs/media/claw-swipe.gif) · [Dagger Flurry animation](docs/media/dagger-flurry.gif) · [Double Slash animation](docs/media/double-slash.gif) · [Hammer Smash animation](docs/media/hammer-smash.gif) · [Scythe Reap animation](docs/media/scythe-reap.gif) · [Spear Sweep animation](docs/media/spear-sweep.gif) · [Spin Slash animation](docs/media/spin-slash.gif) · [Sword Slash animation](docs/media/sword-slash.gif) · [Thrust animation](docs/media/thrust.gif) · [Uppercut animation](docs/media/uppercut.gif) · [Whip Crack animation](docs/media/whip-crack.gif) · [Hit Spark animation](docs/media/hit-spark.gif) · [Hit Flash animation](docs/media/hit-flash.gif) · [Parry animation](docs/media/parry.gif) · [Blunt Hit animation](docs/media/blunt-hit.gif) · [Bullet Impact animation](docs/media/bullet-impact.gif) · [Ricochet animation](docs/media/ricochet.gif) · [Shield Block animation](docs/media/shield-block.gif) · [Ball Lightning animation](docs/media/ball-lightning.gif) · [Chain Lightning animation](docs/media/chain-lightning.gif) · [Charge Up animation](docs/media/charge-up.gif) · [Electrified animation](docs/media/electrified.gif) · [Lightning Strike animation](docs/media/lightning-strike.gif) · [Plasma Ball animation](docs/media/plasma-ball.gif) · [Spark Arc animation](docs/media/spark-arc.gif) · [Storm Cloud animation](docs/media/storm-cloud.gif) · [Tesla Coil animation](docs/media/tesla-coil.gif) · [Thunderclap animation](docs/media/thunderclap.gif) · [Zap Hit animation](docs/media/zap-hit.gif) · [Heavy Landing animation](docs/media/heavy-landing.gif) · [Impact Frame animation (single flash)](docs/media/impact-frame.gif) · [Critical Hit animation](docs/media/crit-hit.gif) · [Ground Slam animation](docs/media/ground-slam.gif) · [Spell Charge animation](docs/media/spell-charge.gif) · [Fireball animation](docs/media/fireball.gif) · [Small Explosion animation](docs/media/small-explosion.gif) · [Big Explosion animation](docs/media/big-explosion.gif) · [Barrel Explosion animation](docs/media/barrel-explosion.gif) · [Dirt Explosion animation](docs/media/dirt-explosion.gif) · [Grenade animation](docs/media/grenade.gif) · [Smoke Bomb animation](docs/media/smoke-bomb.gif) · [Implosion animation](docs/media/implosion.gif) · [Plasma Explosion animation](docs/media/plasma-explosion.gif) · [Firework Burst animation](docs/media/firework-burst.gif) · [Firework Rocket animation](docs/media/firework-rocket.gif) · [Cartoon POW animation](docs/media/cartoon-pow.gif) · [Nuke animation](docs/media/nuke.gif) · [Frost Nova animation](docs/media/frost-nova.gif) · [Ice Spikes animation](docs/media/ice-spikes.gif) · [Ice Shatter animation](docs/media/ice-shatter.gif) · [Ice Crystal animation](docs/media/ice-crystal.gif) · [Snowflake Burst animation](docs/media/snowflake-burst.gif) · [Icicle Fall animation](docs/media/icicle-fall.gif) · [Ice Lance animation](docs/media/ice-lance.gif) · [Frost Breath animation](docs/media/frost-breath.gif) · [Blizzard Vortex animation](docs/media/blizzard-vortex.gif) · [Freeze animation](docs/media/freeze.gif) · [Magic Circle Cast animation](docs/media/magic-circle-cast.gif) · [Fire Ring animation](docs/media/fire-ring.gif) · [Flame Pillar animation](docs/media/flame-pillar.gif) · [Fire Tornado animation](docs/media/fire-tornado.gif) · [Fire Breath animation](docs/media/fire-breath.gif) · [Flamethrower animation](docs/media/flamethrower.gif) · [Campfire animation](docs/media/campfire.gif) · [Brazier animation](docs/media/brazier.gif) · [Candle animation](docs/media/candle.gif) · [Torch animation](docs/media/torch.gif) · [Spirit Flame animation](docs/media/spirit-flame.gif) · [Meteor animation](docs/media/meteor.gif) · [Divine Shield animation](docs/media/divine-shield.gif) · [Blessing animation](docs/media/blessing.gif) · [Halo animation](docs/media/halo.gif) · [Heal animation](docs/media/heal.gif) · [Healing Ring animation](docs/media/healing-ring.gif) · [Holy Pillar animation](docs/media/holy-pillar.gif) · [Smite animation](docs/media/smite.gif) · [Sunburst animation](docs/media/sunburst.gif) · [Feather Burst animation](docs/media/feather-burst.gif) · [Resurrection animation](docs/media/resurrection.gif)

- [x] Runtime playback, library preview, serialized variants, and quality levels
- [x] Heavy Cleave and original Shuriken
- [x] Fireball Throw with spatial cast, travel, and multiple impacts
- [x] Reuse the upstream charge, projectile, and blast in Fireball Throw and compare all three stages
- [x] Port melee, impacts and chained moves
- [ ] Port standalone projectiles
- [ ] Port elemental and status effects, then environment, creatures, and UI
- [x] Support actor-relative Lower, Middle and Upper playback
- [x] Add reusable actor silhouette sampling, recolor and outline
- [ ] Add reusable action timing

## Authoring and license

Find each effect by its ID under `Packages/com.pixelfx.unity/Runtime/`. For example, `moves/fireball-throw` maps to [Effects/moves/fireball-throw](Packages/com.pixelfx.unity/Runtime/Effects/moves/fireball-throw). Each effect keeps its drawing code, particles, dedicated stages, and helpers in its own folder. Shared playback, variants, and the registry live in `Core/`. Painter and texture code live in `Rendering/`.

Runtime and editor code are MIT licensed. Credits for the upstream recipes are included in the package's license and notices. [Authoring guide](docs/authoring.md) · [Codex skill](skills/pixelfx-unity/SKILL.md)
