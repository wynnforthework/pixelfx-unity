using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using UnityEngine.Rendering;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace PixelFx.Editor
{
    internal static class PixelFxValidation
    {
        private const string TestAsset = "Assets/__PixelFxValidation.asset";
        private static readonly Vector3 Target = new Vector3(4.8875f, 0, 0);

        public static void Run()
        {
            ValidateVariants();
            ValidateStages();
            ValidateArrow();
            ValidateBulletTracer();
            ValidateCannonShot();
            ValidateEnergyDisc();
            ValidateLaserBolt();
            ValidatePlasmaShot();
            ValidateRocket();
            ValidateEmpBlast();
            ValidateGlitch();
            ValidateHologram();
            ValidateJetpack();
            ValidateLaserGrid();
            ValidateScanner();
            ValidateTeleporterPad();
            ValidateTractorBeam();
            ValidateWarpIn();
            ValidateWarpOut();
            ValidateBlackHole();
            ValidateCurse();
            ValidateDarkExplosion();
            ValidateEclipse();
            ValidateGraspingHands();
            ValidateHexSigil();
            ValidateLifeSteal();
            ValidateNecroSkulls();
            ValidateShadowFlames();
            ValidateShadowTendrils();
            ValidateSoulDrain();
            ValidateVoidOrb();
            ValidateCoinDrop();
            ValidateDisintegrate();
            ValidateDissolveBurn();
            ValidateEggHatch();
            ValidatePoof();
            ValidateRespawnBeam();
            ValidateShatterDeath();
            ValidateSoulRise();
            ValidateSpawnPortal();
            ValidateSummonRise();
            ValidateBleeding();
            ValidateBurning();
            ValidateCharmed();
            ValidateConfused();
            ValidateCursed();
            ValidateFrozen();
            ValidateHaste();
            ValidatePetrified();
            ValidatePoisoned();
            ValidateRage();
            ValidateSleep();
            ValidateSlowed();
            ValidateStunned();
            ValidateBlinds();
            ValidateBurnAway();
            ValidateCrtOff();
            ValidateDiamondWipe();
            ValidateGlitchWipe();
            ValidateIris();
            ValidatePixelDissolve();
            ValidateShatterWipe();
            ValidateSlashWipe();
            ValidateStarIris();
            ValidateAchievement();
            ValidateCoinCollect();
            ValidateComboCounter();
            ValidateConfetti();
            ValidateCountdown();
            ValidateCritNumber();
            ValidateDamageNumber();
            ValidateExclamation();
            ValidateHealthBarHit();
            ValidateHeartLost();
            ValidateLevelUp();
            ValidateQuestComplete();
            ValidateBubbles();
            ValidateDrip();
            ValidateFountain();
            ValidateGeyser();
            ValidateRainSplash();
            ValidateRipples();
            ValidateSplash();
            ValidateWaterJet();
            ValidateWaterOrb();
            ValidateWaterfall();
            ValidateWaveCrash();
            ValidateWhirlpool();
            ValidateAurora();
            ValidateBlizzard();
            ValidateCherryBlossoms();
            ValidateClouds();
            ValidateFallingLeaves();
            ValidateFireflies();
            ValidateFog();
            ValidateGodRays();
            ValidateRain();
            ValidateShootingStars();
            ValidateSnow();
            ValidateStorm();
            ValidateArcaneBeam();
            ValidateArcaneMissiles();
            ValidateArcaneOrb();
            ValidateBlinkIn();
            ValidateBlinkOut();
            ValidateManaBurst();
            ValidatePortal();
            ValidateRuneCircle();
            ValidateStarFall();
            ValidateTimeStop();
            ValidateBat();
            ValidateBird();
            ValidateButterfly();
            ValidateEyeball();
            ValidateFishSchool();
            ValidateFlyingSkull();
            ValidateFrog();
            ValidateGhost();
            ValidateJellyfish();
            ValidateSlime();
            ValidateSnake();
            ValidateWisp();
            ValidateAcidSplash();
            ValidateBoulder();
            ValidateEarthSpike();
            ValidateHealingBloom();
            ValidateLeafStorm();
            ValidatePoisonCloud();
            ValidateQuake();
            ValidateRootSnare();
            ValidateSporeBurst();
            ValidateThorns();
            ValidateTornado();
            ValidateToxicPuddle();
            ValidateVineWhip();
            ValidateChestOpen();
            ValidateCoinSpin();
            ValidateCollectBurst();
            ValidateCrystalShard();
            ValidateGemSpin();
            ValidateHeartPickup();
            ValidateKeyGlint();
            ValidateLootBeam();
            ValidatePotion();
            ValidatePowerStar();
            ValidateXpOrb();
            ValidateForceField();
            ValidateEnergyCore();
            ValidateMagicMissile();
            ValidatePistolShot();
            ValidateShotgunBlast();
            ValidateSmgBurst();
            ValidateSignalFlare();
            ValidateHomingMissile();
            ValidateArrowShot();
            ValidateIceLanceThrow();
            ValidateDashStrike();
            ValidateEarthStomp();
            ValidateGroundPound();
            ValidateHolySmite();
            ValidateLightningCall();
            ValidateMeteorCall();
            ValidatePistolShots();
            ValidateRocketLauncher();
            ValidateSwordCombo();
            ValidatePlayback();
            ValidateVariantPlacement();
            ValidateActorLayers();
            ValidateActorMask();
            ValidateLightRemoval();
            ImportSample();
            Debug.Log("PixelFX validation passed");
        }

        private static void ValidateLightRemoval()
        {
            var painter = new PixelPainter(3, 3, 1, 1);
            var ink = PixelPainter.Hex(0x120d1c);
            painter.Dot(-1, 0, ink);
            painter.Light(-1, 0, PixelPainter.White, 1);
            painter.Light(0, 0, PixelPainter.White, 1);
            painter.ClearLight(-1, 0);
            painter.Dot(1, 0, ink);
            painter.Light(1, 0, PixelPainter.Hex(0xff8040), 1);
            painter.AttenuateLight(1, 0, 0.2);
            var pixels = new byte[3 * 3 * 4];
            painter.Composite(pixels, false, false, roundRgb: true);
            Check(pixels[12] == 0x12 && pixels[13] == 0x0d && pixels[14] == 0x1c && pixels[15] == 255
                && pixels[16] == 255 && pixels[19] == 255, "ClearLight preserves ink and adjacent light");
            Check(pixels[20] == 0x12 + 51 && pixels[21] == 0x0d + 25 && pixels[22] == 0x1c + 12
                && pixels[23] == 255, "AttenuateLight scales only the light channels");
        }

        private static void ValidateVariants()
        {
            Check(AssetDatabase.LoadMainAssetAtPath(TestAsset) == null, "Validation asset path is available");
            var variant = ScriptableObject.CreateInstance<PixelFxVariant>();
            try
            {
                var settings = PixelFxLibrary.Get(PixelFxLibrary.HeavyCleave).Defaults();
                settings.bladeWidth = 1.5f;
                var placement = new PixelFxPlacement(new Vector3(1, 2, 3), new Vector3(10, 20, 30), new Vector3(2, 0.5f, -1));
                variant.Configure(PixelFxLibrary.HeavyCleave, settings, placement);
                AssetDatabase.CreateAsset(variant, TestAsset);
                AssetDatabase.SaveAssets();
                Resources.UnloadAsset(variant);
                variant = AssetDatabase.LoadAssetAtPath<PixelFxVariant>(TestAsset);
                Check(variant.EffectId == PixelFxLibrary.HeavyCleave && variant.Settings.bladeWidth == 1.5f, "Variant persisted");
                Check(variant.Placement.HasValue && variant.Placement.Value.position == placement.position
                    && variant.Placement.Value.rotation == placement.rotation && variant.Placement.Value.scale == placement.scale,
                    "Variant placement persisted");
                Undo.RecordObject(variant, "PixelFX validation");
                settings.bladeWidth = 0.5f;
                variant.Configure(PixelFxLibrary.HeavyCleave, settings, null);
                Undo.FlushUndoRecordObjects();
                Check(!variant.Placement.HasValue, "Updating without placement clears the saved transform");
                Undo.PerformUndo();
                Check(variant.Settings.bladeWidth == 1.5f && variant.Placement.HasValue
                    && variant.Placement.Value.scale == placement.scale, "Variant undo restores settings and placement");

                var output = Environment.GetEnvironmentVariable("PIXELFX_VALIDATION_OUTPUT");
                foreach (var effect in PixelFxLibrary.Effects)
                {
                    using var preview = new Preview(effect.Id, null, Target.x, true, PixelFxQuality.Full);
                    var thumbnail = preview.CaptureThumbnail(effect.ThumbnailTime);
                    Check(thumbnail.width > 0, "Thumbnail");
                    Object.DestroyImmediate(thumbnail);
                    var timeline = new PixelFxTimeline(effect.Id, null, new PixelFxContext { LandingPoint = Target });
                    using var surface = new PixelFxSurface(timeline, false);
                    float t = effect.ThumbnailTime;
                    Check(timeline.Sample(t, 0, out var stage, out float local, out _, out _, out float strength), "Can sample");
                    surface.Draw(stage, local, strength);
                    var expected = surface.Texture.GetRawTextureData();
                    surface.Draw(stage, local + 0.3f, strength);
                    surface.Draw(stage, local, strength);
                    Check(System.Linq.Enumerable.SequenceEqual(expected, surface.Texture.GetRawTextureData()), "Deterministic backwards seek");
                    if (string.IsNullOrEmpty(output)) continue;
                    Directory.CreateDirectory(output);
                    string name = effect.Id.Substring(effect.Id.IndexOf('/') + 1);
                    File.WriteAllBytes(Path.Combine(output, name + ".png"), surface.Texture.EncodeToPNG());
                }
            }
            finally { AssetDatabase.DeleteAsset(TestAsset); }
        }

        private static void ValidateLightningCall()
        {
            var move = new PixelFxTimeline(PixelFxLibrary.LightningCall, null,
                new PixelFxContext { Quality = PixelFxQuality.Full });
            using var surface = new PixelFxSurface(move, false);
            // The child starts on the first update. Frame 23 is still the leader, then
            // the three stroke peaks arrive on frames 24, 32 and 39 at 30 FPS.
            foreach (int frame in new[] { 24, 32, 39 })
            {
                surface.Draw(PixelFxStage.Single, frame / 30f, 1, PixelFxRenderPass.Front);
                var strike = surface.Texture.GetRawTextureData();
                Check(strike.Any(b => b != 0), "Lightning Call visible strike " + frame);
                surface.Draw(PixelFxStage.Single, (frame - 1) / 30f, 1, PixelFxRenderPass.Front);
                Check(!strike.SequenceEqual(surface.Texture.GetRawTextureData()), "Lightning Call strike transition " + frame);
                surface.Draw(PixelFxStage.Single, frame / 30f, 1, PixelFxRenderPass.Front);
                Check(strike.SequenceEqual(surface.Texture.GetRawTextureData()), "Lightning Call replay " + frame);
            }
            surface.Draw(PixelFxStage.Single, 0, 1);
            Check(surface.Texture.GetRawTextureData().All(b => b == 0), "Lightning Call clears on rewind");
        }

        private static void ValidateHolySmite()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.HolySmite, null,
                new PixelFxContext { Quality = PixelFxQuality.Full });
            var render = timeline.Definition.CreateLayerRenderer(timeline);
            var pixels = new byte[HolySmiteEffect.Width * HolySmiteEffect.Height * 4];
            // Sample the 120 Hz cue directly. A 30 FPS surface skips the child's first three ticks.
            render(pixels, PixelFxStage.Single, 1.0 / 120, 1, PixelFxRenderPass.Front);
            int mark = (HolySmiteEffect.Height - 1 - (HolySmiteEffect.OriginY - 2)) * HolySmiteEffect.Width
                + HolySmiteEffect.OriginX + HolySmiteEffect.TargetX;
            Check(pixels[mark * 4 + 3] == 255, "Holy Smite first glint at the target's feet");
            render(pixels, PixelFxStage.Single, 65.0 / 120, 1, PixelFxRenderPass.Back);
            Check(pixels.All(b => b == 0), "Holy Smite ground stays clear until contact");
            render(pixels, PixelFxStage.Single, 66.0 / 120, 1, PixelFxRenderPass.Back);
            Check(pixels.Any(b => b != 0), "Holy Smite ground wave starts at contact");
            render(pixels, PixelFxStage.Single, 0, 1, PixelFxRenderPass.Combined);
            Check(pixels.All(b => b == 0), "Holy Smite rewind clears the time-zero cue");
        }

        private static void ValidateGroundPound()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.GroundPound, null,
                new PixelFxContext { Quality = PixelFxQuality.Full });
            using var surface = new PixelFxSurface(timeline, false);
            // At 30 FPS the last airborne frame is 18. Rewinding over the cue must clear
            // both the previous contact image and the simulated debris on replay.
            surface.Draw(PixelFxStage.Single, 19f / 30, 1);
            var contact = surface.Texture.GetRawTextureData();
            Check(contact.Any(b => b != 0), "Ground Pound landing flash");
            surface.Draw(PixelFxStage.Single, 1.06f, 1);
            surface.Draw(PixelFxStage.Single, 18f / 30, 1);
            Check(surface.Texture.GetRawTextureData().All(b => b == 0), "Ground Pound airborne frame");
            surface.Draw(PixelFxStage.Single, 19f / 30, 1);
            Check(contact.SequenceEqual(surface.Texture.GetRawTextureData()), "Ground Pound landing replay");
        }

        private static void ValidateEarthStomp()
        {
            var target = new GameObject("Stomp target", typeof(SpriteRenderer));
            var host = new GameObject("Stomp player", typeof(PixelFxPlayer));
            try
            {
                var actor = target.GetComponent<SpriteRenderer>();
                actor.sortingOrder = 17;
                target.transform.position = new Vector3(-3.5f, 2);
                var context = new PixelFxContext
                {
                    Quality = PixelFxQuality.Full,
                    Direction = Vector2.left,
                    Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle, target.transform),
                };
                var player = host.GetComponent<PixelFxPlayer>();
                var handle = player.Play(PixelFxLibrary.EarthStomp, context: context);
                player.Tick(0.5f);
                var layers = Object.FindObjectsOfType<SpriteRenderer>()
                    .Where(r => r.name == "PixelFX " + PixelFxLibrary.EarthStomp).OrderBy(r => r.sortingOrder).ToArray();
                Check(layers.Length == 2 && layers[0].sortingOrder == 16 && layers[1].sortingOrder == 18,
                    "Earth Stomp straddles the target");
                Check(layers.All(r => r.flipX && r.transform.position == Vector3.up * 2), "Earth Stomp mirrored foot placement");
                target.transform.position += Vector3.up;
                player.Tick(0.1f);
                Check(layers.All(r => r.transform.position == Vector3.up * 3), "Earth Stomp follows the target");
                handle.Stop();
                Check(layers.All(r => r == null), "Earth Stomp releases both layers");
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(target);
            }
        }

        private static void ValidateDashStrike()
        {
            var attacker = new GameObject("Dash attacker", typeof(SortingGroup), typeof(SpriteRenderer));
            var target = new GameObject("Dash target", typeof(SortingGroup), typeof(SpriteRenderer));
            var host = new GameObject("Dash playback", typeof(PixelFxPlayer));
            try
            {
                attacker.GetComponent<SortingGroup>().sortingOrder = 5;
                target.GetComponent<SortingGroup>().sortingOrder = 12;
                var start = attacker.transform.position = new Vector3(1, 2);
                var context = new PixelFxContext
                {
                    Quality = PixelFxQuality.Full,
                    Direction = Vector2.left,
                    Binding = new PixelFxActorBinding(attacker.GetComponent<SpriteRenderer>(), PixelFxLayer.Upper, attacker.transform),
                    Hits = new[] { new PixelFxHit(Target, 1, new PixelFxActorBinding(target.GetComponent<SpriteRenderer>(), PixelFxLayer.Upper)) },
                };
                var player = host.GetComponent<PixelFxPlayer>();
                var handle = player.Play(PixelFxLibrary.DashStrike, context: context);
                attacker.transform.position += Vector3.left * (116f / 32);
                player.Tick(8f / 30);
                var sprite = Object.FindObjectsOfType<SpriteRenderer>().Single(r => r.name == "PixelFX " + PixelFxLibrary.DashStrike);
                Check(sprite.transform.position == start && sprite.sortingOrder == 13, "Dash stays at the start and above the target");
                Check(sprite.flipY && sprite.transform.right.x < -0.99f, "Left dash mirrors around the foot pivot");
                attacker.GetComponent<SortingGroup>().sortingOrder = 16;
                player.Tick(1f / 30);
                Check(sprite.sortingOrder == 17 && sprite.transform.position == start, "Dash above both sorting groups");
                handle.Stop();
                Check(sprite == null, "Dash cleanup");
            }
            finally
            {
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(attacker);
                Object.DestroyImmediate(target);
            }
        }

        private static void ValidateIceLanceThrow()
        {
            var context = new PixelFxContext { Quality = PixelFxQuality.Full };
            var move = new PixelFxTimeline(PixelFxLibrary.IceLanceThrow, null, context);
            Check(Mathf.Abs(move.Duration - 4.34f) < 0.00001f, "Ice Lance Throw reference duration");
            Check(!move.Sample(1f / 30, 0, out _, out _, out _, out _, out _), "Ice Lance Throw waits for charge");
            foreach (int frame in new[] { 2, 24, 25, 34, 35 })
            {
                var expected = frame < 25 ? PixelFxStage.Cast : frame < 35 ? PixelFxStage.Flight : PixelFxStage.Impact;
                Check(move.Sample(frame / 30f, 0, out var stage, out _, out var origin, out _, out _)
                    && stage == expected && origin == Vector3.zero, "Ice Lance Throw reference frame " + frame);
            }
            context.LaunchPoint = context.LandingPoint = Target;
            var zero = new PixelFxTimeline(PixelFxLibrary.IceLanceThrow, null, context);
            Check(zero.FlightTime == 0 && zero.Sample(25f / 30, 0, out var hit, out _, out var point, out _, out _)
                && hit == PixelFxStage.Impact && point + IceLanceThrowTimeline.EndOffset == Target,
                "Ice Lance Throw skips flight at zero distance");
        }

        private static void ValidateArrow()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Position = Target, Direction = Vector2.up, Quality = quality };
                var arrow = new PixelFxTimeline(PixelFxLibrary.Arrow, null, context);
                Check(Mathf.Approximately(arrow.Duration, 0.6f) && arrow.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Arrow cycle duration and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(arrow.Sample(0, 0, out var stage, out _, out var tip, out var angle, out _)
                    && stage == PixelFxStage.Single && tip == Target && Mathf.Approximately(angle, 90), "Arrow tip and facing");
                using var surface = new PixelFxSurface(arrow, false);
                byte[] Frame(int i)
                {
                    surface.Draw(stage, i / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }
                var first = Frame(0);
                var last = Frame(17);
                Check(!first.SequenceEqual(last) && first.SequenceEqual(Frame(18)) && last.SequenceEqual(Frame(17)),
                    "Arrow wrap and reverse seek");
                bool wind = false;
                for (int frame = 0; frame < 18; frame++)
                {
                    var pixels = Frame(frame);
                    for (int i = 3; i < pixels.Length; i += 4)
                        if (pixels[i] != 0 && (i / 4) % 112 < 56) wind = true;
                }
                Check(wind == (quality == PixelFxQuality.Full), "Only Full draws a wake behind the feathers");
            }
        }

        private static void ValidateBulletTracer()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.down };
                var tracer = new PixelFxTimeline(PixelFxLibrary.BulletTracer, null, context);
                Check(Mathf.Approximately(tracer.Duration, 0.6f) && tracer.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Bullet Tracer duration and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(tracer.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && Mathf.Approximately(angle, -90),
                    "Bullet Tracer anchor and direction");
                using var surface = new PixelFxSurface(tracer, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }
                var start = Frame(0);
                var last = Frame(17);
                Check(!start.SequenceEqual(last) && start.SequenceEqual(Frame(18)) && last.SequenceEqual(Frame(17)),
                    "Bullet Tracer loop and reverse seek");
                var settings = tracer.Settings.Copy();
                settings.tracerSpeed = 0;
                var still = new PixelFxTimeline(tracer.Id, settings, context);
                using var other = new PixelFxSurface(still, false);
                other.Draw(stage, 0, 1);
                Check(start.SequenceEqual(other.Texture.GetRawTextureData()) == (quality == PixelFxQuality.Simplified),
                    "Bullet Tracer spark drift only affects Full");
                settings.tracerLength = 48;
                using var shortened = new PixelFxSurface(new PixelFxTimeline(tracer.Id, settings, context), false);
                shortened.Draw(stage, 0, 1);
                Check(!start.SequenceEqual(shortened.Texture.GetRawTextureData()), "Bullet Tracer adjustable trail");
            }
        }

        private static void ValidateSmgBurst()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.left };
                var burst = new PixelFxTimeline(PixelFxLibrary.SmgBurst, null, context);
                Check(burst.Duration == 1 && burst.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "SMG Burst runs one cycle in every quality");
                if (quality == PixelFxQuality.Off) continue;
                Check(burst.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && angle == 0 && burst.HitSide == -1,
                    "SMG Burst mirrors around the ground anchor");
                using var surface = new PixelFxSurface(burst, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }

                bool full = quality == PixelFxQuality.Full;
                var first = Frame(0);
                Check((surface.Texture.GetPixel(39, 47).a > 0) == full, "SMG Burst carries older smoke into frame zero");
                Check((surface.Texture.GetPixel(30, 12).a == 1) == full, "SMG Burst casing glint");
                Check((surface.Texture.GetPixel(88, 20).a == 1) == full, "SMG Burst forward spark");
                for (int i = 0; i < 12; i++)
                {
                    // At 30 FPS every other shot begins halfway between two samples.
                    int firstVisibleFrame = (i * 5 + 1) / 2;
                    surface.Draw(stage, firstVisibleFrame / 30f, 1);
                    Check(surface.Texture.GetPixel(56, 31).a == 1, "SMG Burst muzzle flash " + i);
                }
                var last = Frame(29);
                Check((surface.Texture.GetPixel(39, 47).a > 0) == full, "SMG Burst smoke before wrap");
                Check(!first.SequenceEqual(last) && first.SequenceEqual(Frame(30)) && last.SequenceEqual(Frame(29))
                    && first.SequenceEqual(Frame(0)), "SMG Burst wraps and rewinds");
                var settings = burst.Settings.Copy();
                settings.height = 18;
                using var variant = new PixelFxSurface(new PixelFxTimeline(burst.Id, settings, context), false);
                variant.Draw(stage, 0, 1);
                Check(variant.Texture.GetPixel(56, 23).a == 1, "SMG Burst variant changes muzzle height");
            }
        }

        private static void ValidateShotgunBlast()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.left };
                var shot = new PixelFxTimeline(PixelFxLibrary.ShotgunBlast, null, context);
                Check(shot.Duration == 3.2f && shot.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Shotgun Blast duration and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(shot.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && angle == 0 && shot.HitSide == -1,
                    "Shotgun Blast mirrors at the ground anchor");
                using var surface = new PixelFxSurface(shot, false);
                byte[] Frame(PixelFxSurface view, int frame)
                {
                    view.Draw(stage, frame / 30f, 1);
                    return view.Texture.GetRawTextureData();
                }

                var first = Frame(surface, 0);
                Check(surface.Texture.GetPixel(44, 31).a == 1, "Shotgun Blast muzzle height");
                var second = Frame(surface, 1);
                var third = Frame(surface, 2);
                Check(!first.SequenceEqual(second) && !second.SequenceEqual(third), "Shotgun Blast cooling fan");
                bool full = quality == PixelFxQuality.Full;
                Check((surface.Texture.GetPixel(127, 34).a == 1) == full, "Shotgun Blast pellet spray");
                Frame(surface, 3);
                Check(surface.Texture.GetPixel(44, 31).a == 1, "Shotgun Blast last flash at tick 12");
                Frame(surface, 4);
                Check(surface.Texture.GetPixel(44, 31).a < 1 && (surface.Texture.GetPixel(157, 20).a == 1) == full,
                    "Shotgun Blast pellets outlast the flash");

                var settings = shot.Settings.Copy();
                for (int i = 0; i < settings.copperPalette.Length; i++) settings.copperPalette[i] = Color.magenta;
                using var variant = new PixelFxSurface(new PixelFxTimeline(shot.Id, settings, context), false);
                Check(Frame(surface, 12).SequenceEqual(Frame(variant, 12)), "Shotgun Blast waits for the pump");
                var ejected = Frame(surface, 13);
                Check(ejected.SequenceEqual(Frame(variant, 13)) == (quality == PixelFxQuality.Simplified),
                    "Shotgun Blast ejects the shell after 0.42 seconds in Full");
                var rebound = Frame(surface, 28);
                Check((surface.Texture.GetPixel(14, 12).a > 0) == full, "Shotgun Blast shell rebounds above the ground");
                Check(!Frame(surface, 96).Any(b => b != 0), "Shotgun Blast clears at completion");
                Check(rebound.SequenceEqual(Frame(surface, 28)) && ejected.SequenceEqual(Frame(surface, 13))
                    && first.SequenceEqual(Frame(surface, 0)), "Shotgun Blast restores the shell and flash on rewind");
            }
        }

        private static void ValidatePistolShot()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.left };
                var shot = new PixelFxTimeline(PixelFxLibrary.PistolShot, null, context);
                Check(shot.Duration == 1.8f && shot.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Pistol Shot duration and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(shot.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && angle == 0 && shot.HitSide == -1,
                    "Pistol Shot mirrors horizontally at the ground anchor");
                using var surface = new PixelFxSurface(shot, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }

                var hot = Frame(0);
                Check(surface.Texture.GetPixel(44, 31).a == 1, "Pistol Shot muzzle height");
                var cool = Frame(1);
                Check(surface.Texture.GetPixel(44, 31).a == 1 && !hot.SequenceEqual(cool), "Pistol Shot cooler flash");
                var smoke = Frame(12);
                Check(smoke.Any(b => b != 0) == (quality == PixelFxQuality.Full), "Pistol Shot smoke and brass quality");
                Check(!Frame(54).Any(b => b != 0), "Pistol Shot clears at completion");
                Check(smoke.SequenceEqual(Frame(12)) && cool.SequenceEqual(Frame(1)) && hot.SequenceEqual(Frame(0)),
                    "Pistol Shot restores smoke, casing and flash on rewind");
                var settings = shot.Settings.Copy();
                settings.height = 18;
                using var variant = new PixelFxSurface(new PixelFxTimeline(shot.Id, settings, context), false);
                variant.Draw(stage, 0, 1);
                Check(variant.Texture.GetPixel(44, 23).a == 1, "Pistol Shot variant changes muzzle height");
            }
        }

        private static void ValidateMagicMissile()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.left };
                var missile = new PixelFxTimeline(PixelFxLibrary.MagicMissile, null, context);
                Check(missile.Duration == 1.9f && missile.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Magic Missile duration and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(missile.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && angle == 0 && missile.HitSide == -1,
                    "Magic Missile mirrors around the ground anchor");
                using var surface = new PixelFxSurface(missile, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }
                var charge = Frame(4);
                Check(surface.Texture.GetPixel(24, 33).a == 1, "Magic Missile charge at hand height");
                var flight = Frame(18);
                var hit = Frame(25);
                Check(surface.Texture.GetPixel(136, 33).a == 1, "Magic Missile burst at the authored reach");
                Check(Frame(57).Any(b => b != 0) == (quality == PixelFxQuality.Full),
                    "Magic Missile delayed stars survive the final sample only in Full");
                Check(flight.SequenceEqual(Frame(18)) && hit.SequenceEqual(Frame(25)) && charge.SequenceEqual(Frame(4)),
                    "Magic Missile rebuilds the ribbon and burst on rewind");
                var settings = missile.Settings.Copy();
                settings.reach = 64;
                settings.height = 40;
                using var variant = new PixelFxSurface(new PixelFxTimeline(missile.Id, settings, context), false);
                variant.Draw(stage, 25f / 30, 1);
                Check(variant.Texture.GetPixel(88, 47).a == 1, "Magic Missile variant moves the burst");
            }
        }

        private static void ValidateEmpBlast()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.EmpBlast, null, context);
                Check(timeline.Duration == 3.2f && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "EMP Blast duration and surfaces");
                if (quality == PixelFxQuality.Off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }
                // PNG coordinates from the top left, seed 33.
                byte Alpha(byte[] data, int x, int y) => data[4 * ((115 - y) * 152 + x) + 3];
                Check(!Frame(12, PixelFxRenderPass.Back).Any(b => b != 0) && Alpha(Frame(12), 76, 77) == 255,
                    "EMP Blast charge in front");
                Check(Alpha(Frame(13, PixelFxRenderPass.Back), 57, 84) == 255, "EMP Blast rear rim on discharge");
                var dome = Frame(23);
                Check(Alpha(dome, 0, 82) == 255 && Alpha(Frame(23, PixelFxRenderPass.Front), 76, 77) == 15,
                    "EMP Blast ring and translucent glass");
                Check(Alpha(Frame(40), 76, 50) > 0 && Alpha(Frame(41), 76, 50) == 0 &&
                    Alpha(Frame(48), 76, 50) > 0, "EMP Blast strobe and breakup flash");
                bool full = quality == PixelFxQuality.Full;
                Check(Frame(77, PixelFxRenderPass.Front).Any(b => b != 0) == full &&
                    Frame(88, PixelFxRenderPass.Back).Any(b => b != 0) == full, "EMP Blast fragments and smoke");
                Check(!Frame(96).Any(b => b != 0) && dome.SequenceEqual(Frame(23)), "EMP Blast endpoint and rewind");
            }
        }

        private static void ValidateLaserGrid()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.LaserGrid, null, context);
                Check(timeline.Duration == 3 && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Laser Grid duration and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }

                // Seed 31. The right sweeper crosses the floor while the lower rail slides up and down.
                int Pixel(int x, int y) => 4 * ((83 - y) * 128 + x);
                var first = Frame(0);
                Check(first[Pixel(64, 62) + 2] == 255 && first[Pixel(98, 75) + 2] == 255,
                    "Laser Grid horizontal beam and right floor contact");
                var middle = Frame(45);
                Check(middle[Pixel(30, 75) + 2] == 255 && middle[Pixel(98, 75) + 2] < 200,
                    "Laser Grid moving floor contact");
                Check(!first.SequenceEqual(Frame(89)) && first.SequenceEqual(Frame(90))
                    && middle.SequenceEqual(Frame(45)), "Laser Grid loop and rewind");
            }
        }

        private static void ValidateJetpack()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.Jetpack, null, context);
                Check(timeline.Duration == 2 && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Jetpack duration and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }

                // Seed 30, upstream coordinates measured from the top left.
                int Pixel(int x, int y) => 4 * ((115 - y) * 96 + x);
                var first = Frame(0);
                Check(first[Pixel(48, 14) + 1] == 194 && first[Pixel(40, 35) + 2] == 255
                    && first[Pixel(56, 35) + 2] == 255, "Jetpack status light and twin shock diamonds");
                int smokeAlpha = first[Pixel(56, 85) + 3];
                Check(quality == PixelFxQuality.Full ? smokeAlpha == 165 : smokeAlpha < 50,
                    "Jetpack smoke across the loop");
                var middle = Frame(24);
                Check(!first.SequenceEqual(Frame(59)) && first.SequenceEqual(Frame(60))
                    && middle.SequenceEqual(Frame(24)), "Jetpack flicker, loop and rewind");
            }
        }

        private static void ValidateHologram()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.Hologram, null, context);
                Check(timeline.Duration == 4 && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Hologram duration and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }

                // Seed 21, split pixels sampled from each of the three upstream glitches.
                bool Split(byte[] data, int x, int y)
                {
                    int p = 4 * ((103 - y) * 112 + x);
                    return data[p] == 255 && data[p + 1] < 128 && data[p + 2] >= 216 && data[p + 3] == 255;
                }
                var start = Frame(0);
                var first = Frame(28);
                Check(Split(first, 35, 48) && Split(Frame(77), 34, 40) && Split(Frame(104), 50, 52),
                    "Hologram split bands");
                Check(!start.SequenceEqual(Frame(119)) && start.SequenceEqual(Frame(120))
                    && first.SequenceEqual(Frame(28)), "Hologram rotation, loop and rewind");
            }
        }

        private static void ValidateWarpIn()
        {
            var obj = new GameObject("Warp In validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Arrival", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(8, 16, TextureFormat.RGBA32, false);
            texture.SetPixels(Enumerable.Repeat(Color.red, 128).ToArray());
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle, follow: false) };
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    context.Quality = quality;
                    bool off = quality == PixelFxQuality.Off;
                    var timeline = new PixelFxTimeline(PixelFxLibrary.WarpIn, null, context);
                    var h = player.Play(PixelFxLibrary.WarpIn, context: context);
                    Check(h.Duration == 3 && timeline.SurfaceCount == (off ? 0 : 1), "Warp In duration and surfaces");
                    player.Tick(1.8f);
                    Check(actor.enabled && actor.forceRenderingOff == !off, "Warp In scan owns visible sprite only");
                    player.Tick(1f / 30);
                    Check(!h.IsDone && !actor.forceRenderingOff, "Warp In hands back sprite on frame 55");
                    player.Tick(1.2f);
                    Check(h.IsDone && !actor.forceRenderingOff, "Warp In completion");
                    if (off) continue;

                    timeline.ActorToSurface = Matrix4x4.identity;
                    using var surface = new PixelFxSurface(timeline, false);
                    surface.Draw(PixelFxStage.Single, 1.8f, 1, PixelFxRenderPass.Front);
                    var before = surface.Texture.GetRawTextureData();
                    actor.color = Color.blue;
                    surface.Draw(PixelFxStage.Single, 1.8f, 1, PixelFxRenderPass.Front);
                    Check(!before.SequenceEqual(surface.Texture.GetRawTextureData()), "Warp In follows same-frame actor tint");
                    actor.color = Color.white;

                    using var playback = new PixelFxPlayer.Playback(timeline, null, obj.transform, "Default", 0);
                    playback.Time = 2;
                    playback.Draw();
                    playback.Time = 1;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Warp In rewind reclaims sprite");
                    actor.color = Color.clear;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Warp In ignores a fully transparent actor");
                    actor.color = Color.white;
                    actor.sprite = null;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Warp In releases missing sprite");
                    actor.sprite = sprite;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Warp In resumes on a readable sprite");
                }
                context.Quality = PixelFxQuality.Full;
                var active = player.Play(PixelFxLibrary.WarpIn, context: context);
                active.Stop();
                Check(active.WasStopped && !actor.forceRenderingOff, "Warp In restores on stop");
                actor.forceRenderingOff = true;
                player.Play(PixelFxLibrary.WarpIn, context: context).Stop();
                Check(actor.forceRenderingOff, "Warp In respects pre-existing suppression");
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateWarpOut()
        {
            var obj = new GameObject("Warp Out validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Departure", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(8, 16, TextureFormat.RGBA32, false);
            texture.SetPixels(Enumerable.Repeat(Color.red, 128).ToArray());
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle, follow: false) };
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    context.Quality = quality;
                    bool off = quality == PixelFxQuality.Off;
                    var timeline = new PixelFxTimeline(PixelFxLibrary.WarpOut, null, context);
                    var h = player.Play(PixelFxLibrary.WarpOut, context: context);
                    Check(h.Duration == 2.6f && timeline.SurfaceCount == (off ? 0 : 1), "Warp Out duration and surfaces");
                    player.Tick(12f / 30);
                    Check(!actor.forceRenderingOff, "Warp Out keeps source during charge");
                    player.Tick(1f / 30);
                    Check(actor.enabled && actor.forceRenderingOff == !off, "Warp Out handoff on frame 13");
                    player.Tick(2.1f);
                    Check(!h.IsDone && actor.forceRenderingOff == !off, "Warp Out holds visibility through empty tail");
                    player.Tick(0.1f);
                    Check(h.IsDone && !actor.forceRenderingOff, "Warp Out restores on completion");
                    if (off) continue;

                    using var playback = new PixelFxPlayer.Playback(timeline, null, obj.transform, "Default", 0);
                    playback.Time = 1;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Warp Out takes over a readable sprite");
                    playback.Time = 0.2f;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Warp Out restores when rewound into charge");
                    playback.Time = 0.7f;
                    playback.Draw();
                    actor.sprite = null;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Warp Out releases missing sprite");
                    actor.sprite = sprite;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Warp Out resumes on a readable sprite");
                }
                context.Quality = PixelFxQuality.Full;
                var active = player.Play(PixelFxLibrary.WarpOut, context: context);
                player.Tick(0.8f);
                active.Stop();
                Check(active.WasStopped && !actor.forceRenderingOff, "Warp Out restores on stop");
                actor.forceRenderingOff = true;
                active = player.Play(PixelFxLibrary.WarpOut, context: context);
                player.Tick(0.8f);
                active.Stop();
                Check(actor.forceRenderingOff, "Warp Out respects pre-existing suppression");
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateXpOrb()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.XpOrb, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(7);
            var rear = Frame(7, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "XP Orb layers");
            Check(!sample.SequenceEqual(Frame(53)) && sample.SequenceEqual(Frame(7)),
                "XP Orb animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(54)), "XP Orb loop seam");
            Check(!Frame(0).SequenceEqual(Frame(27)), "XP Orb opposite tail directions at the crossing");
            Check(!rear.SequenceEqual(Frame(34, PixelFxRenderPass.Back)), "XP Orb moving pool and shadow");
        }

        private static void ValidatePowerStar()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.PowerStar, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(14);
            var rear = Frame(14, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Power Star layers");
            Check(!sample.SequenceEqual(Frame(47)) && sample.SequenceEqual(Frame(14)),
                "Power Star animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(48)), "Power Star loop seam");
            Check(!rear.SequenceEqual(Frame(12, PixelFxRenderPass.Back)) && !Frame(12).SequenceEqual(Frame(36)),
                "Power Star ray rotation and rocking at both beats");
        }

        private static void ValidatePotion()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Potion, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(24);
            var rear = Frame(24, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Potion layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(24)),
                "Potion animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Potion loop seam");
            Check(!Frame(18).SequenceEqual(Frame(54)), "Potion opposite tilts");
        }

        private static void ValidateLootBeam()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.LootBeam, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(34);
            var rear = Frame(34, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Loot Beam layers");
            Check(!sample.SequenceEqual(Frame(57)) && sample.SequenceEqual(Frame(34)),
                "Loot Beam animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Loot Beam loop seam");
            Check(!rear.SequenceEqual(Frame(57, PixelFxRenderPass.Back)), "Loot Beam moving column and far ring");
        }

        private static void ValidateKeyGlint()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.KeyGlint, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(31);
            var rear = Frame(31, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Key Glint layers");
            Check(!sample.SequenceEqual(Frame(59)) && sample.SequenceEqual(Frame(31)),
                "Key Glint animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(60)), "Key Glint loop seam");
            Check(!Frame(18).SequenceEqual(Frame(30)), "Key Glint shaft sweep and tip flash");
        }

        private static void ValidateHeartPickup()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.HeartPickup, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(6);
            var rear = Frame(6, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Heart Pickup layers");
            Check(!sample.SequenceEqual(Frame(35)) && sample.SequenceEqual(Frame(6)),
                "Heart Pickup animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(36)), "Heart Pickup loop seam");
            Check(!Frame(2).SequenceEqual(Frame(9)), "Heart Pickup primary and echo beats");
        }

        private static void ValidateGemSpin()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.GemSpin, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(18);
            var rear = Frame(18, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Gem Spin layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(18)),
                "Gem Spin animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Gem Spin loop seam");
            Check(!rear.SequenceEqual(Frame(9, PixelFxRenderPass.Back)), "Gem Spin moving floor light");
        }

        private static void ValidateCrystalShard()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.CrystalShard, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(38);
            var rear = Frame(38, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Crystal Shard layers");
            Check(!sample.SequenceEqual(Frame(95)) && sample.SequenceEqual(Frame(38)),
                "Crystal Shard animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(96)), "Crystal Shard loop seam");
            Check(!rear.SequenceEqual(Frame(70, PixelFxRenderPass.Back)), "Crystal Shard orbit changes the far pass");
            byte[] Embers(int seed)
            {
                var settings = timeline.Settings.Copy();
                settings.seed = seed;
                using var full = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.CrystalShard, settings,
                    new PixelFxContext { Quality = PixelFxQuality.Full }), false);
                full.Draw(PixelFxStage.Single, 46 / 30f, 1, PixelFxRenderPass.Front);
                return full.Texture.GetRawTextureData();
            }
            Check(!Embers(8).SequenceEqual(Embers(9)), "Crystal Shard seeded embers after the flare");
        }

        private static void ValidateCollectBurst()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.CollectBurst, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(4);
            var rear = Frame(4, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Collect Burst layers");
            Check(!sample.SequenceEqual(Frame(40)) && sample.SequenceEqual(Frame(4)),
                "Collect Burst animation and rewind");
            Check(Frame(0).Any(b => b != 0) && Frame(18).All(b => b == 0), "Collect Burst simplified rings fade");
            using var detailed = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.CollectBurst, null,
                new PixelFxContext { Quality = PixelFxQuality.Full }), false);
            detailed.Draw(PixelFxStage.Single, 0.6f, 1, PixelFxRenderPass.Front);
            Check(detailed.Texture.GetRawTextureData().Any(b => b != 0), "Collect Burst twinkles outlive the rings");
        }

        private static void ValidateCoinSpin()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.CoinSpin, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(21);
            var rear = Frame(21, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Coin Spin layers");
            Check(!sample.SequenceEqual(Frame(12)) && sample.SequenceEqual(Frame(21)),
                "Coin Spin animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(48)), "Coin Spin loop seam");
            Check(!Frame(0, PixelFxRenderPass.Back).SequenceEqual(Frame(12, PixelFxRenderPass.Back)),
                "Coin Spin shadow narrows edge-on");
        }

        private static void ValidateChestOpen()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ChestOpen, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(34);
            var rear = Frame(34, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Chest Open layers");
            Check(!sample.SequenceEqual(Frame(137)) && sample.SequenceEqual(Frame(34)),
                "Chest Open animation and rewind");
            Check(timeline.Settings.chestCoins == 12 && Frame(102).Any(b => b != 0) && Frame(137).All(b => b == 0),
                "Chest Open dissolves after collecting the loot");
            foreach (int count in new[] { -1, 100 })
            {
                var settings = timeline.Settings.Copy();
                settings.chestCoins = count;
                var adjusted = new PixelFxTimeline(PixelFxLibrary.ChestOpen, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
                Check(adjusted.Settings.chestCoins == (count < 0 ? 0 : ChestOpenEffect.MaxCount), "Chest Open coin bounds");
                using var loot = new PixelFxSurface(adjusted, false);
                loot.Draw(PixelFxStage.Single, 34 / 30f, 1, PixelFxRenderPass.Front);
                Check(!sample.SequenceEqual(loot.Texture.GetRawTextureData()), "Chest Open coin count changes the burst");
            }
        }

        private static void ValidateVineWhip()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.VineWhip, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(16);
            var rear = Frame(16, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Vine Whip layers");
            Check(!sample.SequenceEqual(Frame(41)) && sample.SequenceEqual(Frame(16)),
                "Vine Whip animation and rewind");
            Check(Frame(0).All(b => b == 0) && Frame(0, PixelFxRenderPass.Back).Any(b => b != 0),
                "Vine Whip starts at the ground");
            Check(!Frame(10).SequenceEqual(Frame(16)) && !Frame(16).SequenceEqual(Frame(17)) &&
                Frame(41, PixelFxRenderPass.Combined).All(b => b == 0), "Vine Whip coil, lash, crack and withdrawal");
        }

        private static void ValidateToxicPuddle()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ToxicPuddle, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(45);
            var rear = Frame(45, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Toxic Puddle layers");
            Check(!sample.SequenceEqual(Frame(119)) && sample.SequenceEqual(Frame(45)),
                "Toxic Puddle animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(120)), "Toxic Puddle loop seam");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.puddleHalfWidth = value;
                return new PixelFxTimeline(PixelFxLibrary.ToxicPuddle, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.puddleHalfWidth == 42 && Adjust(-100).Settings.puddleHalfWidth == 16 &&
                Adjust(1000).Settings.puddleHalfWidth == 72, "ToxicPuddle puddleHalfWidth bounds");
            using var adjusted = new PixelFxSurface(Adjust(58), false);
            adjusted.Draw(PixelFxStage.Single, 45 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "ToxicPuddle puddleHalfWidth changes foreground");
        }

        private static void ValidateTornado()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Tornado, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(37);
            var rear = Frame(37, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Tornado layers");
            Check(!sample.SequenceEqual(Frame(59)) && sample.SequenceEqual(Frame(37)),
                "Tornado animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(60)), "Tornado loop seam");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.height = value;
                return new PixelFxTimeline(PixelFxLibrary.Tornado, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.height == 112 && Adjust(-100).Settings.height == 48 &&
                Adjust(1000).Settings.height == 120, "Tornado height bounds");
            using var adjusted = new PixelFxSurface(Adjust(80), false);
            adjusted.Draw(PixelFxStage.Single, 37 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Tornado height changes foreground");
        }

        private static void ValidateThorns()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Thorns, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(23);
            var rear = Frame(23, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Thorns layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(23)),
                "Thorns animation and rewind");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(int value)
            {
                settings.thornCount = value;
                return new PixelFxTimeline(PixelFxLibrary.Thorns, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(timeline.Settings.thornCount == 6 && Adjust(-100).Settings.thornCount == 2 &&
                Adjust(1000).Settings.thornCount == 10, "Thorns thornCount bounds");
            using var adjusted = new PixelFxSurface(Adjust(9), false);
            adjusted.Draw(PixelFxStage.Single, 23 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Thorns thornCount changes foreground");
            using var maximum = new PixelFxSurface(Adjust(10), false);
            maximum.Draw(PixelFxStage.Single, 71 / 30f, 1);
            Check(maximum.Texture.GetRawTextureData().All(v => v == 0), "Thorns last hook sinks before the end");
        }

        private static void ValidateSporeBurst()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.SporeBurst, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(34);
            var rear = Frame(34, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Spore Burst layers");
            Check(!sample.SequenceEqual(Frame(95)) && sample.SequenceEqual(Frame(34)),
                "Spore Burst animation and rewind");
            Check(Frame(0).All(b => b == 0) && Frame(12).Any(b => b != 0), "Spore Burst sprouting");
            Check(!Frame(23).SequenceEqual(Frame(25)) && Frame(79).Any(b => b != 0) &&
                Frame(95).All(b => b == 0), "Spore Burst squash and lingering cloud");
        }

        private static void ValidateRootSnare()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.RootSnare, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(33);
            var rear = Frame(33, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Root Snare layers");
            Check(!sample.SequenceEqual(Frame(80)) && sample.SequenceEqual(Frame(33)),
                "Root Snare animation and rewind");
            Check(Frame(0).All(b => b == 0) && Frame(0, PixelFxRenderPass.Back).Any(b => b != 0),
                "Root Snare opens on floor cracks");
            Check(!Frame(19).SequenceEqual(Frame(33)) && !Frame(52).SequenceEqual(Frame(53)) &&
                Frame(80, PixelFxRenderPass.Combined).All(b => b == 0), "Root Snare cinch, flash, release and fade");
        }

        private static void ValidateQuake()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Quake, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(31);
            var rear = Frame(31, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Quake layers");
            Check(!sample.SequenceEqual(Frame(92)) && sample.SequenceEqual(Frame(31)),
                "Quake animation and rewind");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.reach = value;
                return new PixelFxTimeline(PixelFxLibrary.Quake, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.reach == 118 && Adjust(-100).Settings.reach == 32 &&
                Adjust(1000).Settings.reach == 128, "Quake reach bounds");
            using var adjusted = new PixelFxSurface(Adjust(76), false);
            adjusted.Draw(PixelFxStage.Single, 31 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Quake reach changes foreground");
            Check(Frame(1, PixelFxRenderPass.Combined).All(b => b == 0) && Frame(2).Any(b => b != 0),
                "Quake starts on the first jolt");
            Check(!Frame(15).SequenceEqual(Frame(28)) && Frame(92, PixelFxRenderPass.Combined).All(b => b == 0),
                "Quake later jolts and closure");
        }

        private static void ValidatePoisonCloud()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.PoisonCloud, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(45);
            var rear = Frame(45, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Poison Cloud layers");
            Check(!sample.SequenceEqual(Frame(119)) && sample.SequenceEqual(Frame(45)),
                "Poison Cloud animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(120)), "Poison Cloud loop seam");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.poisonSpread = value;
                return new PixelFxTimeline(PixelFxLibrary.PoisonCloud, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.poisonSpread == 1 && Adjust(-100).Settings.poisonSpread == 0.25f &&
                Adjust(1000).Settings.poisonSpread == 1.125f, "PoisonCloud poisonSpread bounds");
            using var adjusted = new PixelFxSurface(Adjust(0.75f), false);
            adjusted.Draw(PixelFxStage.Single, 45 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "PoisonCloud poisonSpread changes foreground");
        }

        private static void ValidateLeafStorm()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.LeafStorm, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(22);
            var rear = Frame(22, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Leaf Storm layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(22)),
                "Leaf Storm animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Leaf Storm loop seam");
            var preview = new PixelFxTimeline(PixelFxLibrary.LeafStorm, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var actor = new PixelFxSurface(preview, false);
            actor.Draw(PixelFxStage.Single, 22 / 30f, 1);
            Check(!Frame(22, PixelFxRenderPass.Combined).SequenceEqual(actor.Texture.GetRawTextureData()),
                "Leaf Storm inserts the preview actor between the leaves");
        }

        private static void ValidateHealingBloom()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.HealingBloom, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(36);
            var rear = Frame(36, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Healing Bloom layers");
            Check(!sample.SequenceEqual(Frame(98)) && sample.SequenceEqual(Frame(36)),
                "Healing Bloom animation and rewind");
            Check(Frame(0).All(b => b == 0) && Frame(98).All(b => b == 0), "Healing Bloom clears after wilting");
            Check(Frame(12).Any(b => b != 0) && !Frame(22).SequenceEqual(Frame(36)) &&
                !Frame(52).SequenceEqual(Frame(69)), "Healing Bloom shoot, bud, heart and shedding");
        }

        private static void ValidateEarthSpike()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.EarthSpike, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            Check(timeline.Settings.height == 62 && timeline.Settings.glowPalette.Length == 5,
                "Earth Spike height and glow defaults");
            var rear = Frame(15, PixelFxRenderPass.Back);
            var front = Frame(15);
            Check(front.Any(b => b != 0) && rear.Any(b => b != 0) && !front.SequenceEqual(rear),
                "Earth Spike floor and rear shard separated from main spike");
            Check(Frame(0, PixelFxRenderPass.Back).Any(b => b != 0), "Earth Spike starts without the stomp delay");
            Check(!front.SequenceEqual(Frame(49)) && !front.SequenceEqual(Frame(88)) &&
                front.SequenceEqual(Frame(15)), "Earth Spike split, crumble and rewind");
            var settings = timeline.Settings.Copy();
            settings.height = float.NaN;
            var fallback = new PixelFxTimeline(PixelFxLibrary.EarthSpike, settings, new PixelFxContext());
            Check(fallback.Settings.height == 62, "Earth Spike invalid height");
            settings.height = 1000;
            var taller = new PixelFxTimeline(PixelFxLibrary.EarthSpike, settings,
                new PixelFxContext { Quality = PixelFxQuality.Simplified });
            Check(taller.Settings.height == 80, "Earth Spike maximum height");
            using var high = new PixelFxSurface(taller, false);
            high.Draw(PixelFxStage.Single, 0.5f, 1, PixelFxRenderPass.Front);
            Check(!front.SequenceEqual(high.Texture.GetRawTextureData()), "Earth Spike height changes shape");
        }

        private static void ValidateBoulder()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Boulder, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(17);
            var rear = Frame(17, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Boulder layers");
            Check(!sample.SequenceEqual(Frame(68)) && sample.SequenceEqual(Frame(17)),
                "Boulder animation and rewind");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.boulderRadius = value;
                return new PixelFxTimeline(PixelFxLibrary.Boulder, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.boulderRadius == 11 && Adjust(-100).Settings.boulderRadius == 5 &&
                Adjust(1000).Settings.boulderRadius == 18, "Boulder boulderRadius bounds");
            using var adjusted = new PixelFxSurface(Adjust(15), false);
            adjusted.Draw(PixelFxStage.Single, 17 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Boulder boulderRadius changes foreground");
            Check(Frame(14, PixelFxRenderPass.Back).All(x => x == 0) &&
                Frame(15, PixelFxRenderPass.Back).Any(x => x != 0), "Boulder hits between frames 14 and 15");
            adjusted.Draw(PixelFxStage.Single, 14 / 30f, 1, PixelFxRenderPass.Back);
            Check(adjusted.Texture.GetRawTextureData().Any(x => x != 0), "Boulder larger radius lands earlier");
        }

        private static void ValidateAcidSplash()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.AcidSplash, null,
                new PixelFxContext { Quality = PixelFxQuality.Full }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(11);
            var rear = Frame(11, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Acid Splash layers");
            Check(!sample.SequenceEqual(Frame(83)) && sample.SequenceEqual(Frame(11)),
                "Acid Splash animation and rewind");
            Check(Frame(8, PixelFxRenderPass.Back).All(x => x == 0) && Frame(8).Any(x => x != 0),
                "Acid Splash before contact");
            Check(Frame(68, PixelFxRenderPass.Back).Any(x => x != 0) &&
                Frame(83, PixelFxRenderPass.Back).All(x => x == 0), "Acid Splash cooling pit and fade");
            Check(sample.SequenceEqual(Frame(11)), "Acid Splash deterministic replay after pit fade");
        }

        private static void ValidateWisp()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Wisp, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(16);
            var rear = Frame(16, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Wisp layers");
            Check(!sample.SequenceEqual(Frame(95)) && sample.SequenceEqual(Frame(16)),
                "Wisp animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(96)), "Wisp loop seam");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.wispHover = value;
                return new PixelFxTimeline(PixelFxLibrary.Wisp, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.wispHover == 36 && Adjust(-100).Settings.wispHover == 20 &&
                Adjust(1000).Settings.wispHover == 44, "Wisp wispHover bounds");
            using var adjusted = new PixelFxSurface(Adjust(42), false);
            adjusted.Draw(PixelFxStage.Single, 16 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Wisp wispHover changes foreground");
            Check(!rear.SequenceEqual(Frame(64, PixelFxRenderPass.Back)), "Wisp moving floor light");
        }

        private static void ValidateSnake()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Snake, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(12);
            var rear = Frame(12, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Snake layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(12)),
                "Snake animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Snake loop seam");
            Check(!rear.SequenceEqual(Frame(23, PixelFxRenderPass.Back)), "Snake shadow responds to moving humps");
        }

        private static void ValidateSlime()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Slime, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(35);
            var rear = Frame(35, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Slime layers");
            Check(!sample.SequenceEqual(Frame(53)) && sample.SequenceEqual(Frame(35)),
                "Slime animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(54)), "Slime loop seam");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.slimeHop = value;
                return new PixelFxTimeline(PixelFxLibrary.Slime, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.slimeHop == 24 && Adjust(-100).Settings.slimeHop == 8 &&
                Adjust(1000).Settings.slimeHop == 36, "Slime slimeHop bounds");
            using var adjusted = new PixelFxSurface(Adjust(32), false);
            adjusted.Draw(PixelFxStage.Single, 35 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Slime slimeHop changes foreground");
            Check(!Frame(28, PixelFxRenderPass.Back).SequenceEqual(Frame(30, PixelFxRenderPass.Back)),
                "Slime goo detaches after liftoff");
            Check(!Frame(44).SequenceEqual(sample), "Slime landing squash");
        }

        private static void ValidateJellyfish()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Jellyfish, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(10);
            var rear = Frame(10, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Jellyfish layers");
            Check(!sample.SequenceEqual(Frame(95)) && sample.SequenceEqual(Frame(10)),
                "Jellyfish animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(96)), "Jellyfish loop seam");
            Check(!sample.SequenceEqual(Frame(34)) && !Frame(58).SequenceEqual(Frame(82)), "Jellyfish both beats");
        }

        private static void ValidateGhost()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Ghost, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(25);
            var rear = Frame(25, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Ghost layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(25)),
                "Ghost animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Ghost loop seam");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.ghostHover = value;
                return new PixelFxTimeline(PixelFxLibrary.Ghost, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.ghostHover == 14 && Adjust(-100).Settings.ghostHover == 8 &&
                Adjust(1000).Settings.ghostHover == 44, "Ghost ghostHover bounds");
            using var adjusted = new PixelFxSurface(Adjust(26), false);
            adjusted.Draw(PixelFxStage.Single, 25 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Ghost ghostHover changes foreground");
            adjusted.Draw(PixelFxStage.Single, 25 / 30f, 1, PixelFxRenderPass.Back);
            Check(!rear.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Ghost shadow responds to height");
        }

        private static void ValidateFrog()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Frog, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(42);
            var rear = Frame(42, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Frog layers");
            Check(!sample.SequenceEqual(Frame(77)) && sample.SequenceEqual(Frame(42)),
                "Frog animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(78)), "Frog loop seam");
            Check(!rear.SequenceEqual(Frame(0, PixelFxRenderPass.Back)), "Frog airborne shadow");
            Check(!sample.SequenceEqual(Frame(45)) && !Frame(47).SequenceEqual(Frame(50)), "Frog catch and landing");
        }

        private static void ValidateFlyingSkull()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.FlyingSkull, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(64);
            var rear = Frame(64, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Flying Skull layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(64)),
                "Flying Skull animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Flying Skull loop seam");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.skullHover = value;
                return new PixelFxTimeline(PixelFxLibrary.FlyingSkull, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.skullHover == 40 && Adjust(-100).Settings.skullHover == 30 &&
                Adjust(1000).Settings.skullHover == 50, "FlyingSkull skullHover bounds");
            using var adjusted = new PixelFxSurface(Adjust(48), false);
            adjusted.Draw(PixelFxStage.Single, 64 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "FlyingSkull skullHover changes foreground");
            Check(timeline.Settings.skullFloor, "Flying Skull default floor");
            settings.skullFloor = false;
            using var floating = new PixelFxSurface(Adjust(40), false);
            floating.Draw(PixelFxStage.Single, 64 / 30f, 1, PixelFxRenderPass.Back);
            Check(floating.Texture.GetRawTextureData().All(b => b == 0), "Flying Skull no floor");
            floating.Draw(PixelFxStage.Single, 64 / 30f, 1, PixelFxRenderPass.Front);
            Check(floating.Texture.GetRawTextureData().SequenceEqual(sample), "Flying Skull floor and body independent");
        }

        private static void ValidateFishSchool()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.FishSchool, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(126);
            var rear = Frame(126, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Fish School layers");
            Check(!sample.SequenceEqual(Frame(143)) && sample.SequenceEqual(Frame(126)),
                "Fish School animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(144)), "Fish School loop seam");
        }

        private static void ValidateEyeball()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Eyeball, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(23);
            var rear = Frame(23, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Eyeball layers");
            Check(!sample.SequenceEqual(Frame(95)) && sample.SequenceEqual(Frame(23)),
                "Eyeball animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(96)), "Eyeball loop seam");
            var settings = timeline.Settings.Copy();
            PixelFxTimeline Adjust(float value)
            {
                settings.eyeballHover = value;
                return new PixelFxTimeline(PixelFxLibrary.Eyeball, settings, new PixelFxContext { Quality = PixelFxQuality.Simplified });
            }
            Check(Adjust(float.NaN).Settings.eyeballHover == 48 && Adjust(-100).Settings.eyeballHover == 42 &&
                Adjust(1000).Settings.eyeballHover == 70, "Eyeball eyeballHover bounds");
            using var adjusted = new PixelFxSurface(Adjust(60), false);
            adjusted.Draw(PixelFxStage.Single, 23 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Eyeball eyeballHover changes foreground");
            adjusted.Draw(PixelFxStage.Single, 23 / 30f, 1, PixelFxRenderPass.Back);
            Check(rear.SequenceEqual(adjusted.Texture.GetRawTextureData()), "Eyeball shadow stays on the ground");
        }

        private static void ValidateButterfly()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Butterfly, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(35);
            var rear = Frame(35, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Butterfly layers");
            Check(!sample.SequenceEqual(Frame(95)) && sample.SequenceEqual(Frame(35)),
                "Butterfly animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(96)), "Butterfly loop seam");
            Check(!Frame(0).SequenceEqual(Frame(2)) && !Frame(35).SequenceEqual(Frame(60)),
                "Butterfly folded wings and flight");
        }

        private static void ValidateBird()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Bird, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(5);
            var rear = Frame(5, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Bird layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(5)),
                "Bird animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Bird loop seam");
            Check(!Frame(1).SequenceEqual(Frame(6)) && !Frame(47).SequenceEqual(Frame(60)), "Bird downstroke and glide");
        }

        private static void ValidateBat()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Bat, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(8);
            var rear = Frame(8, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Bat layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(8)),
                "Bat animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Bat loop seam");
            var eyes = timeline.Settings.Copy();
            eyes.palette[8] = Color.green;
            using var tinted = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.Bat, eyes,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }), false);
            tinted.Draw(PixelFxStage.Single, 8 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(tinted.Texture.GetRawTextureData()), "Bat eye palette");
        }

        private static void ValidateTimeStop()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.TimeStop, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(35);
            var rear = Frame(35, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Time Stop layers");
            Check(!sample.SequenceEqual(Frame(107)) && sample.SequenceEqual(Frame(35)),
                "Time Stop animation and rewind");
            var freeze = Frame(56);
            Check(!freeze.SequenceEqual(Frame(70)) && !freeze.SequenceEqual(sample) &&
                Frame(92).All(b => b == 0) && freeze.SequenceEqual(Frame(56)), "Time Stop freeze, crack, shatter and restore");
        }

        private static void ValidateStarFall()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.StarFall, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(25);
            var rear = Frame(25, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Star Fall layers");
            Check(!sample.SequenceEqual(Frame(74)) && sample.SequenceEqual(Frame(25)),
                "Star Fall animation and rewind");
            Check(Frame(7).Any(b => b != 0) && Frame(65).All(b => b == 0) &&
                Frame(65, PixelFxRenderPass.Back).Any(b => b != 0), "Star Fall flight and lingering ground glow");
        }

        private static void ValidateRuneCircle()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.RuneCircle, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(27);
            var rear = Frame(27, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Rune Circle layers");
            Check(!sample.SequenceEqual(Frame(119)) && sample.SequenceEqual(Frame(27)),
                "Rune Circle animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(120)), "Rune Circle loop seam");
        }

        private static void ValidatePortal()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Portal, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(26);
            var rear = Frame(26, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Portal layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(26)),
                "Portal animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Portal loop seam");
            var settings = timeline.Settings.Copy();
            settings.arcanePortalWidth = 21;
            settings.arcanePortalHeight = 25;
            using var changed = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.Portal, settings,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }), false);
            changed.Draw(PixelFxStage.Single, 26 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(changed.Texture.GetRawTextureData()), "Portal radii change the well");
            changed.Draw(PixelFxStage.Single, 26 / 30f, 1, PixelFxRenderPass.Back);
            Check(rear.SequenceEqual(changed.Texture.GetRawTextureData()), "Portal radii keep floor placement");
        }

        private static void ValidateManaBurst()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ManaBurst, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(14);
            var rear = Frame(14, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Mana Burst layers");
            Check(!sample.SequenceEqual(Frame(53)) && sample.SequenceEqual(Frame(14)),
                "Mana Burst animation and rewind");
            Check(Frame(35).Any(b => b != 0) && Frame(50).All(b => b == 0), "Mana Burst final rune and fade");
        }

        private static void ValidateBlinkOut()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.BlinkOut, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(16);
            var rear = Frame(16, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Blink Out layers");
            Check(!sample.SequenceEqual(Frame(47)) && sample.SequenceEqual(Frame(16)),
                "Blink Out animation and rewind");
            Frame(9);
            Check(!timeline.HasReplacement, "Blink Out caster before flash");
            Frame(10);
            Check(timeline.HasReplacement, "Blink Out takes over at flash");
            Check(Frame(30, PixelFxRenderPass.Back).Any(b => b != 0) &&
                Frame(34, PixelFxRenderPass.Back).All(b => b == 0), "Blink Out afterimage fades");
        }

        private static void ValidateBlinkIn()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.BlinkIn, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(15);
            var rear = Frame(15, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Blink In layers");
            Check(!sample.SequenceEqual(Frame(41)) && sample.SequenceEqual(Frame(15)),
                "Blink In animation and rewind");
            Frame(14);
            Check(timeline.HasReplacement, "Blink In mask before arrival");
            Frame(15);
            Check(!timeline.HasReplacement, "Blink In handoff on arrival");
        }

        private static void ValidateArcaneOrb()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ArcaneOrb, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(17);
            var rear = Frame(17, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Arcane Orb layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(17)),
                "Arcane Orb animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Arcane Orb loop seam");
        }

        private static void ValidateArcaneMissiles()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ArcaneMissiles, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(29);
            var rear = Frame(29, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Arcane Missiles layers");
            Check(!sample.SequenceEqual(Frame(52)) && sample.SequenceEqual(Frame(29)),
                "Arcane Missiles animation and rewind");
            Check(Frame(12, PixelFxRenderPass.Back).All(b => b == 0) &&
                Frame(37, PixelFxRenderPass.Back).Any(b => b != 0), "Floor lights begin on impact");
        }

        private static void ValidateArcaneBeam()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ArcaneBeam, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(16);
            var rear = Frame(16, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Arcane Beam layers");
            Check(!sample.SequenceEqual(Frame(35)) && sample.SequenceEqual(Frame(16)),
                "Arcane Beam animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(36)), "Arcane Beam loop seam");
        }

        private static void ValidateStorm()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Storm, null,
                new PixelFxContext { Quality = PixelFxQuality.Full }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(90);
            var rear = Frame(90, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Storm layers");
            Check(!sample.SequenceEqual(Frame(91)) && sample.SequenceEqual(Frame(90)),
                "Storm animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(300)), "Storm loop seam");
            Check(!rear.SequenceEqual(Frame(89, PixelFxRenderPass.Back)), "Storm leader and first strike");
            Check(!rear.SequenceEqual(Frame(99, PixelFxRenderPass.Back)), "Storm secondary stroke");
            Check(!rear.SequenceEqual(Frame(201, PixelFxRenderPass.Back)) &&
                rear.SequenceEqual(Frame(90, PixelFxRenderPass.Back)), "Storm particle reset after sheet lightning");
        }

        private static void ValidateSnow()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Snow, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(117);
            var rear = Frame(117, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Snow layers");
            Check(!sample.SequenceEqual(Frame(359)) && sample.SequenceEqual(Frame(117)),
                "Snow animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(360)), "Snow loop seam");
        }

        private static void ValidateShootingStars()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ShootingStars, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(165);
            var rear = Frame(165, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Shooting Stars layers");
            Check(!sample.SequenceEqual(Frame(299)) && sample.SequenceEqual(Frame(165)),
                "Shooting Stars animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(300)), "Shooting Stars loop seam");
        }

        private static void ValidateRain()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Rain, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(71);
            var rear = Frame(71, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Rain layers");
            Check(!sample.SequenceEqual(Frame(239)) && sample.SequenceEqual(Frame(71)),
                "Rain animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(240)), "Rain loop seam");
            var settings = timeline.Settings.Copy();
            settings.rainDensity = 0;
            using var dry = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.Rain, settings,
                new PixelFxContext { Quality = PixelFxQuality.Full }), false);
            dry.Draw(PixelFxStage.Single, 71 / 30f, 1, PixelFxRenderPass.Front);
            Check(dry.Texture.GetRawTextureData().All(b => b == 0), "Rain zero density suppresses drops");
            dry.Draw(PixelFxStage.Single, 71 / 30f, 1, PixelFxRenderPass.Back);
            Check(dry.Texture.GetRawTextureData().Any(b => b != 0), "Rain zero density keeps the wet floor");
        }

        private static void ValidateGodRays()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.GodRays, null,
                new PixelFxContext { Quality = PixelFxQuality.Full }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(124);
            var rear = Frame(124, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "God Rays layers");
            Check(!sample.SequenceEqual(Frame(299)) && sample.SequenceEqual(Frame(124)),
                "God Rays animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(300)), "God Rays loop seam");
        }

        private static void ValidateFog()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Fog, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(90);
            var rear = Frame(90, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Fog layers");
            Check(!sample.SequenceEqual(Frame(359)) && sample.SequenceEqual(Frame(90)),
                "Fog animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(360)), "Fog loop seam");
        }

        private static void ValidateFireflies()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Fireflies, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(82);
            var rear = Frame(82, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Fireflies layers");
            Check(!sample.SequenceEqual(Frame(359)) && sample.SequenceEqual(Frame(82)),
                "Fireflies animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(360)), "Fireflies loop seam");
        }

        private static void ValidateFallingLeaves()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.FallingLeaves, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(113);
            var rear = Frame(113, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Falling Leaves layers");
            Check(!sample.SequenceEqual(Frame(299)) && sample.SequenceEqual(Frame(113)),
                "Falling Leaves animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(300)), "Falling Leaves loop seam");
            var tint = timeline.Settings.Copy();
            Check(tint.palette.Length == 18, "Falling Leaves three ramps");
            for (int i = 6; i < 18; i++) tint.palette[i] = Color.blue;
            using var recolored = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.FallingLeaves, tint,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }), false);
            recolored.Draw(PixelFxStage.Single, 113 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(recolored.Texture.GetRawTextureData()), "Falling Leaves secondary colors");
        }

        private static void ValidateClouds()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Clouds, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(144);
            var rear = Frame(144, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Clouds layers");
            Check(!sample.SequenceEqual(Frame(359)) && sample.SequenceEqual(Frame(144)),
                "Clouds animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(360)), "Clouds loop seam");
        }

        private static void ValidateCherryBlossoms()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.CherryBlossoms, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(102);
            var rear = Frame(102, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Cherry Blossoms layers");
            Check(!sample.SequenceEqual(Frame(299)) && sample.SequenceEqual(Frame(102)),
                "Cherry Blossoms animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(300)), "Cherry Blossoms loop seam");
        }

        private static void ValidateBlizzard()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Blizzard, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(60);
            var rear = Frame(60, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Blizzard layers");
            Check(!sample.SequenceEqual(Frame(239)) && sample.SequenceEqual(Frame(60)),
                "Blizzard animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(240)), "Blizzard loop seam");
        }

        private static void ValidateAurora()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Aurora, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(124);
            var rear = Frame(124, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Aurora layers");
            Check(!sample.SequenceEqual(Frame(359)) && sample.SequenceEqual(Frame(124)),
                "Aurora animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(360)), "Aurora loop seam");
            var tint = timeline.Settings.Copy();
            Check(tint.palette.Length == 14, "Aurora lower and upper palettes");
            for (int i = 7; i < 14; i++) tint.palette[i] = Color.red;
            using var changed = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.Aurora, tint,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }), false);
            changed.Draw(PixelFxStage.Single, 124 / 30f, 1);
            Check(!sample.SequenceEqual(changed.Texture.GetRawTextureData()), "Aurora upper tint");
        }

        private static void ValidateWhirlpool()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Whirlpool, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(21);
            var rear = Frame(21, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Whirlpool layers");
            Check(!sample.SequenceEqual(Frame(89)) && sample.SequenceEqual(Frame(21)),
                "Whirlpool animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(90)), "Whirlpool loop seam");
        }

        private static void ValidateWaveCrash()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.WaveCrash, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(33);
            var rear = Frame(33, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Wave Crash layers");
            Check(!sample.SequenceEqual(Frame(95)) && sample.SequenceEqual(Frame(33)),
                "Wave Crash animation and rewind");
            Check(!Frame(35).SequenceEqual(Frame(36)) && !Frame(36).SequenceEqual(Frame(39))
                && Frame(95).All(x => x == 0), "Wave Crash curl, contact and fade");
        }

        private static void ValidateWaterfall()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Waterfall, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(19);
            var rear = Frame(19, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Waterfall layers");
            Check(!sample.SequenceEqual(Frame(59)) && sample.SequenceEqual(Frame(19)),
                "Waterfall animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(60)), "Waterfall loop seam");
            var bare = timeline.Settings.Copy();
            bare.waterfallLedge = false;
            using var stream = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.Waterfall, bare,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }), false);
            stream.Draw(PixelFxStage.Single, 19 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(stream.Texture.GetRawTextureData()), "Waterfall hidden ledge");
            stream.Draw(PixelFxStage.Single, 19 / 30f, 1, PixelFxRenderPass.Back);
            Check(rear.SequenceEqual(stream.Texture.GetRawTextureData()), "Waterfall independent pool");
        }

        private static void ValidateWaterOrb()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.WaterOrb, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(28);
            var rear = Frame(28, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Water Orb layers");
            Check(!sample.SequenceEqual(Frame(89)) && sample.SequenceEqual(Frame(28)),
                "Water Orb animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(90)), "Water Orb loop seam");
            var settings = timeline.Settings.Copy();
            settings.waterOrbRadius = 29;
            using var larger = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.WaterOrb, settings,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }), false);
            larger.Draw(PixelFxStage.Single, 28 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(larger.Texture.GetRawTextureData()), "Water Orb radius and drip");
        }

        private static void ValidateWaterJet()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.WaterJet, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(12);
            var rear = Frame(12, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.All(b => b == 0), "Water Jet layers");
            Check(!sample.SequenceEqual(Frame(29)) && sample.SequenceEqual(Frame(12)),
                "Water Jet animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(30)), "Water Jet loop seam");
            var settings = timeline.Settings.Copy();
            settings.waterJetLength = 64;
            var jet = new PixelFxTimeline(PixelFxLibrary.WaterJet, settings,
                new PixelFxContext { Quality = PixelFxQuality.Simplified, Direction = Vector2.up });
            Check(jet.Sample(0, 0, out _, out _, out _, out var angle, out _) &&
                Mathf.Approximately(angle, 90), "Water Jet vertical nozzle");
            using var shorter = new PixelFxSurface(jet, false);
            shorter.Draw(PixelFxStage.Single, 12 / 30f, 1);
            Check(!sample.SequenceEqual(shorter.Texture.GetRawTextureData()), "Water Jet length");
        }

        private static void ValidateSplash()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Splash, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(8);
            var rear = Frame(8, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Splash layers");
            Check(!sample.SequenceEqual(Frame(74)) && sample.SequenceEqual(Frame(8)),
                "Splash animation and rewind");
            var hidden = timeline.Settings.Copy();
            hidden.splashStone = false;
            using var noStone = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.Splash, hidden,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }), false);
            noStone.Draw(PixelFxStage.Single, 3 / 30f, 1, PixelFxRenderPass.Front);
            Check(!Frame(3).SequenceEqual(noStone.Texture.GetRawTextureData()), "Splash stone before contact");
            noStone.Draw(PixelFxStage.Single, 8 / 30f, 1, PixelFxRenderPass.Front);
            Check(sample.SequenceEqual(noStone.Texture.GetRawTextureData()), "Splash contact independent of stone");
        }

        private static void ValidateRipples()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Ripples, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(19);
            var rear = Frame(19, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Ripples layers");
            Check(!sample.SequenceEqual(Frame(59)) && sample.SequenceEqual(Frame(19)),
                "Ripples animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(60)), "Ripples loop seam");
            Check(!Frame(0).SequenceEqual(Frame(4)) && !Frame(4).SequenceEqual(Frame(10)),
                "Ripples contact, rebound and spreading front crest");
        }

        private static void ValidateRainSplash()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.RainSplash, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(23);
            var rear = Frame(23, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Rain Splash layers");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(23)),
                "Rain Splash animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(72)), "Rain Splash loop seam");
            Check(!rear.SequenceEqual(Frame(31, PixelFxRenderPass.Back)), "Rain Splash moving reflection");
        }

        private static void ValidateGeyser()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Geyser, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(56);
            var rear = Frame(56, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Geyser layers");
            Check(!sample.SequenceEqual(Frame(149)) && sample.SequenceEqual(Frame(56)),
                "Geyser animation and rewind");
            Check(Frame(34).Count(b => b != 0) < Frame(45).Count(b => b != 0)
                && Frame(149).All(b => b == 0), "Geyser pressure build and fade");
            var low = timeline.Settings.Copy();
            low.height = 48;
            using var lowSurface = new PixelFxSurface(new PixelFxTimeline(PixelFxLibrary.Geyser, low,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }), false);
            lowSurface.Draw(PixelFxStage.Single, 56 / 30f, 1, PixelFxRenderPass.Front);
            Check(!sample.SequenceEqual(lowSurface.Texture.GetRawTextureData()), "Geyser height");
        }

        private static void ValidateFountain()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Fountain, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(17);
            var rear = Frame(17, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Fountain layers");
            Check(!sample.SequenceEqual(Frame(59)) && sample.SequenceEqual(Frame(17)),
                "Fountain animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(60)), "Fountain loop seam");
        }

        private static void ValidateDrip()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Drip, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(32);
            var rear = Frame(32, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Drip layers");
            Check(!sample.SequenceEqual(Frame(47)) && sample.SequenceEqual(Frame(32)),
                "Drip animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(48)), "Drip loop seam");
            Check(!Frame(35, PixelFxRenderPass.Back).SequenceEqual(Frame(37, PixelFxRenderPass.Back))
                && !Frame(43, PixelFxRenderPass.Back).SequenceEqual(Frame(45, PixelFxRenderPass.Back)),
                "Drip primary and rebound waves");
        }

        private static void ValidateBubbles()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Bubbles, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(34);
            var rear = Frame(34, PixelFxRenderPass.Back);
            Check(sample.Any(b => b != 0) && rear.Any(b => b != 0) && !sample.SequenceEqual(rear), "Bubbles layers");
            Check(!sample.SequenceEqual(Frame(119)) && sample.SequenceEqual(Frame(34)),
                "Bubbles animation and rewind");
            Check(Frame(0).SequenceEqual(Frame(120)), "Bubbles loop seam");
        }

        private static void ValidateQuestComplete()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.QuestComplete, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(39);
            Check(sample.Any(b => b != 0) && Frame(39, PixelFxRenderPass.Back).All(b => b == 0),
                "Quest Complete foreground");
            Check(!sample.SequenceEqual(Frame(77)) && sample.SequenceEqual(Frame(39)),
                "Quest Complete animation and rewind");
            Check(!Frame(30).SequenceEqual(Frame(36)) && Frame(0).All(b => b == 0)
                && Frame(77).All(b => b == 0), "Quest Complete seal, check and roll");
        }

        private static void ValidateLevelUp()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.LevelUp, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var far = Frame(15, PixelFxRenderPass.Back);
            var near = Frame(15);
            Check(far.Any(b => b != 0) && near.Any(b => b != 0) && !far.SequenceEqual(near), "Level Up split pillar and arcs");
            Check(Frame(45).Any(b => b != 0) && Frame(95).All(b => b == 0) && near.SequenceEqual(Frame(15)),
                "Level Up title without mask, fade and rewind");
        }

        private static void ValidateHeartLost()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.HeartLost, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(19);
            Check(sample.Any(b => b != 0) && Frame(19, PixelFxRenderPass.Back).All(b => b == 0),
                "Heart Lost foreground");
            Check(!sample.SequenceEqual(Frame(44)) && sample.SequenceEqual(Frame(19)),
                "Heart Lost animation and rewind");
            Check(!Frame(0).SequenceEqual(Frame(12)) && Frame(34).Any(b => b != 0)
                && Frame(44).All(b => b == 0), "Heart Lost crack, empty socket and fade");
        }

        private static void ValidateHealthBarHit()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.HealthBarHit, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(22);
            Check(sample.Any(b => b != 0) && Frame(22, PixelFxRenderPass.Back).All(b => b == 0),
                "Health Bar Hit foreground");
            Check(!sample.SequenceEqual(Frame(59)) && sample.SequenceEqual(Frame(22)),
                "Health Bar Hit animation and rewind");
            Check(!Frame(5).SequenceEqual(Frame(8)) && !Frame(17).SequenceEqual(Frame(33))
                && Frame(59).All(b => b == 0), "Health Bar Hit impact, delayed drain and exit");
        }

        private static void ValidateExclamation()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Exclamation, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(5);
            Check(sample.Any(b => b != 0) && Frame(5, PixelFxRenderPass.Back).All(b => b == 0),
                "Exclamation foreground");
            Check(!sample.SequenceEqual(Frame(41)) && sample.SequenceEqual(Frame(5)),
                "Exclamation animation and rewind");
            Check(!Frame(2).SequenceEqual(Frame(15)) && Frame(41).All(b => b == 0), "Exclamation spring and pop");
        }

        private static void ValidateDamageNumber()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.DamageNumber, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(7);
            Check(sample.Any(b => b != 0) && Frame(7, PixelFxRenderPass.Back).All(b => b == 0),
                "Damage Number foreground");
            Check(!sample.SequenceEqual(Frame(31)) && sample.SequenceEqual(Frame(7)),
                "Damage Number animation and rewind");
            Check(!Frame(11).SequenceEqual(Frame(13)) && !Frame(16).SequenceEqual(Frame(19))
                && Frame(31).All(b => b == 0), "Damage Number landing, bounce and exit");
        }

        private static void ValidateCritNumber()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.CritNumber, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(13);
            Check(sample.Any(b => b != 0) && Frame(13, PixelFxRenderPass.Back).All(b => b == 0),
                "Crit Number foreground");
            Check(!sample.SequenceEqual(Frame(44)) && sample.SequenceEqual(Frame(13)),
                "Crit Number animation and rewind");
            Check(Frame(44).All(b => b == 0) && !Frame(0).SequenceEqual(Frame(30)), "Crit Number collapse");
        }

        private static void ValidateCountdown()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Countdown, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(26);
            Check(sample.Any(b => b != 0) && Frame(26, PixelFxRenderPass.Back).All(b => b == 0),
                "Countdown foreground");
            Check(!sample.SequenceEqual(Frame(92)) && sample.SequenceEqual(Frame(26)),
                "Countdown animation and rewind");
            Check(!sample.SequenceEqual(Frame(66)) && !Frame(66).SequenceEqual(Frame(92)), "Countdown word and fade");
        }

        private static void ValidateConfetti()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Confetti, null,
                new PixelFxContext { Quality = PixelFxQuality.Full }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var rear = Frame(12, PixelFxRenderPass.Back);
            var paper = Frame(18);
            Check(Frame(0, PixelFxRenderPass.Back).All(b => b == 0) && rear.Any(b => b != 0)
                && Frame(48, PixelFxRenderPass.Back).All(b => b == 0), "Confetti smoke behind actor");
            Check(paper.Any(b => b != 0) && !paper.SequenceEqual(Frame(75)) && Frame(101).All(b => b == 0)
                && paper.SequenceEqual(Frame(18)), "Confetti flutter, fade and rewind");
        }

        private static void ValidateComboCounter()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ComboCounter, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(12);
            Check(sample.Any(b => b != 0) && Frame(12, PixelFxRenderPass.Back).All(b => b == 0),
                "Combo Counter foreground");
            Check(!sample.SequenceEqual(Frame(43)) && sample.SequenceEqual(Frame(12)),
                "Combo Counter animation and rewind");
        }

        private static void ValidateCoinCollect()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.CoinCollect, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var far = Frame(15, PixelFxRenderPass.Back);
            var near = Frame(15);
            Check(far.Any(b => b != 0) && near.Any(b => b != 0) && !near.SequenceEqual(far), "Coin Collect split ground ring");
            Check(!near.SequenceEqual(Frame(42)) && Frame(73).All(b => b == 0) && near.SequenceEqual(Frame(15)),
                "Coin Collect flights, exit and rewind");
        }

        private static void ValidateAchievement()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Achievement, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(32);
            Check(sample.Any(b => b != 0) && Frame(32, PixelFxRenderPass.Back).All(b => b == 0),
                "Achievement foreground");
            Check(!sample.SequenceEqual(Frame(71)) && sample.SequenceEqual(Frame(32)),
                "Achievement animation and rewind");
        }

        private static void ValidateStarIris()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.StarIris, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(12);
            Check(sample.Any(b => b != 0) && Frame(12, PixelFxRenderPass.Back).All(b => b == 0),
                "Star Iris draws in front");
            var covered = Frame(32);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Star Iris incomplete cover");
            Check(Frame(65).All(b => b == 0) && sample.SequenceEqual(Frame(12)),
                "Star Iris clears and rewinds");
        }

        private static void ValidateSlashWipe()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.SlashWipe, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(9);
            Check(sample.Any(b => b != 0) && Frame(9, PixelFxRenderPass.Back).All(b => b == 0),
                "Slash Wipe draws in front");
            var covered = Frame(24);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Slash Wipe incomplete cover");
            Check(Frame(50).All(b => b == 0) && sample.SequenceEqual(Frame(9)),
                "Slash Wipe clears and rewinds");
        }

        private static void ValidateShatterWipe()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.ShatterWipe, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(46);
            Check(sample.Any(b => b != 0) && Frame(46, PixelFxRenderPass.Back).All(b => b == 0),
                "Shatter Wipe draws in front");
            var covered = Frame(39);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Shatter Wipe incomplete cover");
            Check(Frame(83).All(b => b == 0) && sample.SequenceEqual(Frame(46)),
                "Shatter Wipe clears and rewinds");
        }

        private static void ValidatePixelDissolve()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.PixelDissolve, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(14);
            Check(sample.Any(b => b != 0) && Frame(14, PixelFxRenderPass.Back).All(b => b == 0),
                "Pixel Dissolve draws in front");
            var covered = Frame(31);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Pixel Dissolve incomplete cover");
            Check(Frame(65).All(b => b == 0) && sample.SequenceEqual(Frame(14)),
                "Pixel Dissolve clears and rewinds");
        }

        private static void ValidateIris()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Iris, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(14);
            Check(sample.Any(b => b != 0) && Frame(14, PixelFxRenderPass.Back).All(b => b == 0),
                "Iris draws in front");
            var covered = Frame(32);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Iris incomplete cover");
            Check(Frame(65).All(b => b == 0) && sample.SequenceEqual(Frame(14)),
                "Iris clears and rewinds");
        }

        private static void ValidateGlitchWipe()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.GlitchWipe, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(12);
            Check(sample.Any(b => b != 0) && Frame(12, PixelFxRenderPass.Back).All(b => b == 0),
                "Glitch Wipe draws in front");
            var covered = Frame(25);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Glitch Wipe incomplete cover");
            Check(Frame(53).All(b => b == 0) && sample.SequenceEqual(Frame(12)),
                "Glitch Wipe clears and rewinds");
        }

        private static void ValidateDiamondWipe()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.DiamondWipe, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(13);
            Check(sample.Any(b => b != 0) && Frame(13, PixelFxRenderPass.Back).All(b => b == 0),
                "Diamond Wipe draws in front");
            var covered = Frame(28);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Diamond Wipe incomplete cover");
            Check(Frame(59).All(b => b == 0) && sample.SequenceEqual(Frame(13)),
                "Diamond Wipe clears and rewinds");
        }

        private static void ValidateCrtOff()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.CrtOff, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(13);
            Check(sample.Any(b => b != 0) && Frame(13, PixelFxRenderPass.Back).All(b => b == 0),
                "CRT Off draws in front");
            var covered = Frame(28);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("CRT Off incomplete cover");
            // The last 30 FPS sample still contains a faint refresh band along the bottom.
            var final = Frame(59);
            byte peak = 0;
            for (int i = 3; i < final.Length; i += 4)
            {
                if (i >= 5 * 320 * 4 && final[i] != 0) throw new InvalidOperationException("CRT Off refresh band");
                if (final[i] > peak) peak = final[i];
            }
            Check(peak == 6 && Frame(60).All(b => b == 0) && sample.SequenceEqual(Frame(13)),
                "CRT Off warm-up, end and rewind");
        }

        private static void ValidateBurnAway()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.BurnAway, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(23);
            Check(sample.Any(b => b != 0) && Frame(23, PixelFxRenderPass.Back).All(b => b == 0),
                "Burn Away draws in front");
            var covered = Frame(42);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Burn Away incomplete cover");
            Check(Frame(89).All(b => b == 0) && sample.SequenceEqual(Frame(23)),
                "Burn Away clears and rewinds");
        }

        private static void ValidateBlinds()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Blinds, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: false);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var sample = Frame(10);
            Check(sample.Any(b => b != 0) && Frame(10, PixelFxRenderPass.Back).All(b => b == 0),
                "Blinds draws in front");
            var covered = Frame(28);
            for (int i = 3; i < covered.Length; i += 4)
                if (covered[i] != 255) throw new InvalidOperationException("Blinds incomplete cover");
            Check(Frame(59).All(b => b == 0) && sample.SequenceEqual(Frame(10)),
                "Blinds clears and rewinds");
        }

        private static void ValidateStunned()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Stunned, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var far = Frame(0, PixelFxRenderPass.Back);
            var near = Frame(0);
            Check(far.Any(b => b == 255) && !far.SequenceEqual(near) && !far.SequenceEqual(Frame(7, PixelFxRenderPass.Back)),
                "Stunned orbit changes depth");
            Check(near.SequenceEqual(Frame(60)), "Stunned loop");
        }

        private static void ValidateSlowed()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Slowed, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var dial = Frame(0, PixelFxRenderPass.Back);
            Check(!dial.SequenceEqual(Frame(18, PixelFxRenderPass.Back)) &&
                dial.SequenceEqual(Frame(72, PixelFxRenderPass.Back)), "Slowed quarter turn and reset");
            int rim = 4 * ((75 - 15) * 64 + 32) + 3;
            Check(dial[rim] == 255 && Frame(0)[rim] == 0, "Slowed clock behind the actor");
        }

        private static void ValidateSleep()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Sleep, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var opening = Frame(0);
            Check(!timeline.IsLayered(PixelFxStage.Single) && Frame(12, PixelFxRenderPass.Back).All(b => b == 0),
                "Sleep uses only the foreground");
            Check(!opening.SequenceEqual(Frame(12)) && opening.SequenceEqual(Frame(72)),
                "Sleep letters grow and loop");
        }

        private static void ValidateRage()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Rage, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var opening = Frame(0);
            for (int i = 0; i < 36; i++)
            {
                Frame(i);
                Check(timeline.HasReplacement == (i >= 1 && i <= 4 || i == 9 || i == 10), "Rage shudder " + i);
            }
            Check(!opening.SequenceEqual(Frame(2)) && opening.SequenceEqual(Frame(36)), "Rage heartbeat and loop");
        }

        private static void ValidatePoisoned()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Poisoned, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var first = Frame(5);
            Check(timeline.HasReplacement && !first.SequenceEqual(Frame(29)) && first.SequenceEqual(Frame(53)),
                "Poisoned alternate blister sites and complete loop");
            var far = Frame(5, PixelFxRenderPass.Back);
            Check(far.Where((b, i) => i % 4 == 3 && i / 4 / 72 > 9).Any(b => b == 255) &&
                far.Where((b, i) => i % 4 == 3 && i / 4 / 72 <= 9).All(b => b < 255), "Poisoned far arc above feet");
        }

        private static void ValidatePetrified()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Petrified, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            Frame(28);
            Check(!timeline.HasReplacement, "Petrified live sprite while stone advances");
            var statue = Frame(29);
            Check(timeline.HasReplacement && !statue.SequenceEqual(Frame(60)), "Petrified statue and cracks");
            var debris = Frame(71);
            Check(timeline.HasReplacement && debris.Any(b => b != 0) &&
                statue.SequenceEqual(Frame(29)) && debris.SequenceEqual(Frame(71)), "Petrified replay through shatter");
        }

        private static void ValidateHaste()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Haste, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var echoes = Frame(0, PixelFxRenderPass.Back);
            bool FarContour(byte[] data)
            {
                for (int i = 3; i < data.Length; i += 4)
                    if (i / 4 % 100 < 32 && data[i] == 255) return true;
                return false;
            }
            Check(FarContour(echoes) && !FarContour(Frame(0)), "Haste silhouettes behind the actor");
            Check(!echoes.SequenceEqual(Frame(1, PixelFxRenderPass.Back)) &&
                echoes.SequenceEqual(Frame(36, PixelFxRenderPass.Back)), "Haste scrolling bands and seam");
        }

        private static void ValidateFrozen()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Frozen, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var chilled = Frame(0);
            Check(timeline.HasReplacement && !chilled.SequenceEqual(Frame(1)) &&
                !chilled.SequenceEqual(Frame(31)) && chilled.SequenceEqual(Frame(60)), "Frozen shivers once per second");
            Check(Frame(0, PixelFxRenderPass.Back)[4 * (9 * 72 + 36) + 3] == 255, "Frozen ground crust");
        }

        private static void ValidateCursed()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Cursed, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            int skull = 4 * ((83 - 26) * 64 + 32) + 3;
            Check(Frame(0)[skull] < 255 && Frame(36)[skull] == 255 && Frame(63)[skull] < 255,
                "Cursed skull hangs above the head only during the middle of the cycle");
            Check(Frame(0, PixelFxRenderPass.Back)[4 * (7 * 64 + 32) + 3] == 255 &&
                Frame(72).SequenceEqual(Frame(0)), "Cursed foot pool and seam");
        }

        private static void ValidateConfused()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Confused, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Front)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var opening = Frame(0);
            int pupil = 4 * ((77 - 35) * 60 + 31);
            Check(opening[pupil] == 255 && opening[pupil + 1] == 255 &&
                Frame(0, PixelFxRenderPass.Back)[pupil + 3] < 255, "Confused foreground gaze");
            Check(!opening.SequenceEqual(Frame(3)) && opening.SequenceEqual(Frame(72)), "Confused pop and loop");
        }

        private static void ValidateCharmed()
        {
            var timeline = new PixelFxTimeline(PixelFxLibrary.Charmed, null,
                new PixelFxContext { Quality = PixelFxQuality.Simplified }, previewActor: true);
            using var surface = new PixelFxSurface(timeline, false);
            byte[] Frame(int index, PixelFxRenderPass pass)
            {
                surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                return surface.Texture.GetRawTextureData();
            }
            var face = Frame(0, PixelFxRenderPass.Front);
            int eye = 4 * ((75 - (68 - 38 + 4)) * 60 + 31);
            Check(face[eye] == 255 && face[eye + 1] == 255 && face[eye + 2] == 255, "Charmed eye light");
            Check(Frame(0, PixelFxRenderPass.Back)[eye + 3] < 255 &&
                !Frame(8, PixelFxRenderPass.Front).SequenceEqual(face) &&
                Frame(72, PixelFxRenderPass.Front).SequenceEqual(face), "Charmed layers and loop");
        }

        private static void ValidateBurning()
        {
            var player = new GameObject("Burning validation", typeof(PixelFxPlayer)).GetComponent<PixelFxPlayer>();
            var actor = new GameObject("Burning actor", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(16, 32, TextureFormat.RGBA32, false);
            texture.SetPixels(Enumerable.Repeat(Color.gray, 512).ToArray());
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 16, 32), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle) };
            try
            {
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    context.Quality = quality;
                    bool visible = quality != PixelFxQuality.Off;
                    var handle = player.Play(PixelFxLibrary.Burning, context: context);
                    Check(actor.forceRenderingOff == visible && handle.Duration == 1.2f, "Burning white silhouette");
                    player.Tick(2f / 30);
                    Check(!actor.forceRenderingOff, "Burning releases the sprite during the orange tint");
                    player.Tick(0.54f);
                    Check(actor.forceRenderingOff == visible, "Burning second tick");
                    handle.Stop();
                    Check(!actor.forceRenderingOff, "Burning stop restores actor");
                    actor.sprite = null;
                    handle = player.Play(PixelFxLibrary.Burning, context: context);
                    Check(!actor.forceRenderingOff, "Burning no mask");
                    handle.Stop();
                    actor.sprite = sprite;
                }
            }
            finally
            {
                Object.DestroyImmediate(player.gameObject);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateBleeding()
        {
            var obj = new GameObject("Bleeding validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Bleeding source", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(12, 20, TextureFormat.RGBA32, false);
            var pixels = new Color[12 * 20];
            for (int y = 0; y < 20; y++)
            for (int x = 1; x < 9; x++) pixels[y * 12 + x] = Color.white;
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 12, 20), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle) };
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                byte[] spray = null;
                foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
                {
                    context.Quality = quality;
                    var timeline = new PixelFxTimeline(PixelFxLibrary.Bleeding, null, context);
                    var handle = player.Play(PixelFxLibrary.Bleeding, context: context);
                    bool off = quality == PixelFxQuality.Off;
                    Check(handle.Duration == 2.4f && timeline.SurfaceCount == (off ? 0 : 1), "Bleeding one cycle");
                    player.Tick(1.2f);
                    Check(!handle.IsDone && actor.enabled && !actor.forceRenderingOff, "Bleeding keeps the actor visible");
                    player.Tick(1.2f);
                    Check(handle.IsDone && !handle.WasStopped, "Bleeding completion");
                    if (off) continue;

                    timeline.ActorToSurface = Matrix4x4.identity;
                    using var surface = new PixelFxSurface(timeline, false);
                    byte[] Frame(int i, PixelFxRenderPass pass = PixelFxRenderPass.Front)
                    {
                        surface.Draw(PixelFxStage.Single, i / 30f, 1, pass);
                        return surface.Texture.GetRawTextureData();
                    }

                    var first = Frame(0);
                    int head = 4 * ((55 - (46 - 19)) * 60 + 30) + 3;
                    Check(first[head] > 0 && Frame(6)[head] == 0 && Frame(36)[head] == first[head],
                        "Bleeding flashes twice on the silhouette");
                    var early = Frame(4);
                    if (quality == PixelFxQuality.Full) spray = early;
                    else Check(!spray.SequenceEqual(early), "Bleeding Simplified omits spray");
                    Check(first.SequenceEqual(Frame(72)) && early.SequenceEqual(Frame(4)), "Bleeding loop and rewind");
                    var pool = Frame(4, PixelFxRenderPass.Back);
                    actor.flipX = true;
                    Check(!pool.SequenceEqual(Frame(4, PixelFxRenderPass.Back)) && !early.SequenceEqual(Frame(4)),
                        "Bleeding follows flipped wound edges and pool");
                    actor.flipX = false;
                    actor.sprite = null;
                    Check(Frame(4).All(b => b == 0) && Frame(4, PixelFxRenderPass.Back).Any(b => b != 0),
                        "Bleeding keeps only the pool without a mask");
                    actor.sprite = sprite;
                    Check(early.SequenceEqual(Frame(4)), "Bleeding restores the sprite on the same frame");
                }
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateSummonRise()
        {
            byte[] fullBreak = null;
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.SummonRise, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 4.6f && timeline.SurfaceCount == (off ? 0 : 1), "Summon Rise timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var runes = Frame(24, PixelFxRenderPass.Back);
                var burst = Frame(35);
                var back = Frame(70, PixelFxRenderPass.Back);
                var front = Frame(70, PixelFxRenderPass.Front);
                int eye = 4 * ((115 - (94 - 34)) * 176 + 88 - 4) + 3;
                Check(runes.Any(b => b != 0) && back[eye] < 255 && front[eye] == 255,
                    "Summon Rise floor behind actor and eye flare in front");
                if (quality == PixelFxQuality.Full) fullBreak = burst;
                else Check(!burst.SequenceEqual(fullBreak), "Summon Rise Simplified skips rubble and smoke");
                Check(Frame(116).Any(b => b != 0) && Frame(137).All(b => b == 0) &&
                    Frame(0).All(b => b == 0) && burst.SequenceEqual(Frame(35)) &&
                    front.SequenceEqual(Frame(70, PixelFxRenderPass.Front)), "Summon Rise fade and deterministic rewind");
            }
        }

        private static void ValidateSpawnPortal()
        {
            byte[] fullBurst = null;
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.SpawnPortal, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3.8f && timeline.SurfaceCount == (off ? 0 : 1), "Spawn Portal timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var opening = Frame(5);
                var back = Frame(15, PixelFxRenderPass.Back);
                var front = Frame(15, PixelFxRenderPass.Front);
                int center = 4 * ((149 - 122) * 208 + 104) + 3;
                Check(back[center] == 255 && front.Any(b => b != 0) && !front.SequenceEqual(back),
                    "Spawn Portal vortex behind actor and near lip in front");
                var burst = Frame(35);
                var collapse = Frame(67);
                Check(!opening.SequenceEqual(burst) && !burst.SequenceEqual(collapse) && collapse.Any(b => b != 0),
                    "Spawn Portal opening, eruption and collapse");
                if (quality == PixelFxQuality.Full) fullBurst = burst;
                else Check(!burst.SequenceEqual(fullBurst), "Spawn Portal Simplified omits debris and wisps");
                Check(Frame(113).All(b => b == 0) && opening.SequenceEqual(Frame(5)) &&
                    burst.SequenceEqual(Frame(35)) && collapse.SequenceEqual(Frame(67)),
                    "Spawn Portal clear tail and deterministic rewind");
            }
        }

        private static void ValidateSoulRise()
        {
            var obj = new GameObject("Soul Rise validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Soul source", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(8, 16, TextureFormat.RGBA32, false);
            texture.SetPixels(Enumerable.Repeat(Color.red, 128).ToArray());
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle, follow: false) };
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    context.Quality = quality;
                    bool off = quality == PixelFxQuality.Off;
                    var timeline = new PixelFxTimeline(PixelFxLibrary.SoulRise, null, context);
                    var handle = player.Play(PixelFxLibrary.SoulRise, context: context);
                    Check(handle.Duration == 3.2f && timeline.SurfaceCount == (off ? 0 : 1), "Soul Rise timing and surfaces");
                    player.Tick(1.8f);
                    Check(actor.enabled && !actor.forceRenderingOff && !handle.IsDone, "Soul Rise keeps the actor visible");
                    player.Tick(1.41f);
                    Check(handle.IsDone && !actor.forceRenderingOff, "Soul Rise completion");
                    if (off) continue;

                    timeline.ActorToSurface = Matrix4x4.identity;
                    using var surface = new PixelFxSurface(timeline, false);
                    byte[] Frame(int frame, PixelFxRenderPass pass)
                    {
                        surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                        return surface.Texture.GetRawTextureData();
                    }
                    var soul = Frame(54, PixelFxRenderPass.Front);
                    Check(soul.Any(b => b != 0) && Frame(95, PixelFxRenderPass.Front).All(b => b == 0) &&
                        soul.SequenceEqual(Frame(54, PixelFxRenderPass.Front)), "Soul Rise fades and rewinds");
                    actor.sprite = null;
                    Check(Frame(54, PixelFxRenderPass.Front).All(b => b == 0) &&
                        Frame(16, PixelFxRenderPass.Back).Any(b => b != 0) && Frame(16, PixelFxRenderPass.Front).Any(b => b != 0),
                        "Soul Rise keeps both ring arcs without a body mask");
                    actor.sprite = sprite;
                    Check(soul.SequenceEqual(Frame(54, PixelFxRenderPass.Front)), "Soul Rise recovers after sprite reassignment");
                }
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateShatterDeath()
        {
            var obj = new GameObject("Shatter Death validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Frozen actor", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(8, 16, TextureFormat.RGBA32, false);
            texture.SetPixels(Enumerable.Repeat(Color.red, 128).ToArray());
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle, follow: false) };
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    context.Quality = quality;
                    bool off = quality == PixelFxQuality.Off;
                    var timeline = new PixelFxTimeline(PixelFxLibrary.ShatterDeath, null, context);
                    var handle = player.Play(PixelFxLibrary.ShatterDeath, context: context);
                    Check(handle.Duration == 3.3f && timeline.SurfaceCount == (off ? 0 : 1), "Shatter Death timing and surfaces");
                    player.Tick(41f / 30);
                    Check(!actor.forceRenderingOff, "Shatter Death keeps the actor visible during freezing");
                    player.Tick(1f / 30);
                    Check(actor.enabled && actor.forceRenderingOff == !off, "Shatter Death actor handoff at frame 42");
                    player.Tick(1.91f);
                    Check(handle.IsDone && !actor.forceRenderingOff, "Shatter Death completion restores the actor");
                    if (off) continue;

                    timeline.ActorToSurface = Matrix4x4.identity;
                    using var surface = new PixelFxSurface(timeline, false);
                    byte[] Front(int frame)
                    {
                        surface.Draw(PixelFxStage.Single, frame / 30f, 1, PixelFxRenderPass.Front);
                        return surface.Texture.GetRawTextureData();
                    }
                    var frozen = Front(27);
                    var pieces = Front(55);
                    Check(!frozen.SequenceEqual(pieces) && frozen.SequenceEqual(Front(27)) && pieces.SequenceEqual(Front(55)),
                        "Shatter Death reproduces the shell and flying facets on rewind");
                    using var playback = new PixelFxPlayer.Playback(timeline, null, obj.transform, "Default", 0);
                    playback.Time = 2;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Shatter Death hides the source after breakup");
                    playback.Time = 1;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Shatter Death rewind releases the source");
                    actor.sprite = null;
                    playback.Time = 2;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Shatter Death leaves missing sprites alone");
                    actor.sprite = sprite;
                }
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateRespawnBeam()
        {
            var obj = new GameObject("Respawn Beam validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Respawning actor", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(8, 16, TextureFormat.RGBA32, false);
            texture.SetPixels(Enumerable.Repeat(Color.red, 128).ToArray());
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle, follow: false) };
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    context.Quality = quality;
                    bool off = quality == PixelFxQuality.Off;
                    var timeline = new PixelFxTimeline(PixelFxLibrary.RespawnBeam, null, context);
                    var handle = player.Play(PixelFxLibrary.RespawnBeam, context: context);
                    Check(handle.Duration == 2.5f && timeline.SurfaceCount == (off ? 0 : 1), "Respawn Beam timing and surfaces");
                    player.Tick(41f / 30);
                    Check(actor.enabled && actor.forceRenderingOff == !off, "Respawn Beam owns the sprite during the scan");
                    player.Tick(1f / 30);
                    Check(!handle.IsDone && !actor.forceRenderingOff, "Respawn Beam hands back the sprite on frame 42");
                    player.Tick(1.11f);
                    Check(handle.IsDone && !actor.forceRenderingOff, "Respawn Beam completion");
                    if (off) continue;

                    using var playback = new PixelFxPlayer.Playback(timeline, null, obj.transform, "Default", 0);
                    playback.Time = 2;
                    playback.Draw();
                    playback.Time = 0.9f;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Respawn Beam rewind reclaims the sprite");
                    actor.sprite = null;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Respawn Beam releases a missing sprite");
                    actor.sprite = sprite;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Respawn Beam resumes on a readable sprite");
                }
                context.Quality = PixelFxQuality.Full;
                var active = player.Play(PixelFxLibrary.RespawnBeam, context: context);
                active.Stop();
                Check(active.WasStopped && !actor.forceRenderingOff, "Respawn Beam restores the actor on stop");
                actor.forceRenderingOff = true;
                player.Play(PixelFxLibrary.RespawnBeam, context: context).Stop();
                Check(actor.forceRenderingOff, "Respawn Beam preserves pre-existing suppression");
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidatePoof()
        {
            byte[] fullCloud = null;
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.Poof, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 1.6f && timeline.SurfaceCount == (off ? 0 : 1), "Poof timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var floor = Frame(0, PixelFxRenderPass.Back);
                var flash = Frame(0, PixelFxRenderPass.Front);
                int center = 4 * ((91 - 63) * 112 + 56) + 3;
                Check(floor.Any(b => b != 0) && floor[center] < flash[center] && flash[center] == 255,
                    "Poof floor light behind the actor and white pop in front");
                var cloud = Frame(7);
                Check(cloud.Any(b => b != 0) && !cloud.SequenceEqual(Frame(24)), "Poof cloud changes as it rises");
                if (quality == PixelFxQuality.Full) fullCloud = cloud;
                else Check(!cloud.SequenceEqual(fullCloud), "Poof Simplified omits decorative particles");
                Check(Frame(47).All(b => b == 0) && cloud.SequenceEqual(Frame(7)) &&
                    flash.SequenceEqual(Frame(0, PixelFxRenderPass.Front)), "Poof clear tail and deterministic rewind");
            }
        }

        private static void ValidateEggHatch()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.EggHatch, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3.1f && timeline.SurfaceCount == (off ? 0 : 1), "Egg Hatch timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int index, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, index / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var shadow = Frame(0, PixelFxRenderPass.Back);
                var intact = Frame(0, PixelFxRenderPass.Front);
                int middle = 4 * ((95 - 74) * 120 + 60) + 3;
                Check(shadow[middle] == 0 && shadow.Any(b => b != 0) && intact[middle] == 255,
                    "Egg Hatch shell in front and contact shadow behind");
                var first = Frame(11);
                var second = Frame(28);
                var third = Frame(44);
                Check(!first.SequenceEqual(second) && !second.SequenceEqual(third), "Egg Hatch progressive cracking");
                var closed = Frame(59, PixelFxRenderPass.Front);
                var burst = Frame(60, PixelFxRenderPass.Front);
                int crown = 4 * ((95 - 67) * 120 + 60) + 3;
                Check(closed[crown] == 255 && !closed.SequenceEqual(burst), "Egg Hatch shell opens at frame 60");
                var pieces = Frame(78);
                Check(!pieces.SequenceEqual(Frame(92)) && first.SequenceEqual(Frame(11)) &&
                    burst.SequenceEqual(Frame(60, PixelFxRenderPass.Front)) && pieces.SequenceEqual(Frame(78)),
                    "Egg Hatch deterministic breakup after rewind");
            }
        }

        private static void ValidateDissolveBurn()
        {
            var obj = new GameObject("Dissolve Burn validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Subject", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(8, 16, TextureFormat.RGBA32, false);
            texture.SetPixels(Enumerable.Repeat(Color.cyan, 128).ToArray());
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle) };
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    context.Quality = quality;
                    bool off = quality == PixelFxQuality.Off;
                    var tl = new PixelFxTimeline(PixelFxLibrary.DissolveBurn, null, context);
                    var handle = player.Play(PixelFxLibrary.DissolveBurn, context: context);
                    Check(handle.Duration == 3.6f && tl.SurfaceCount == (off ? 0 : 1), "Dissolve Burn duration and surfaces");
                    Check(actor.enabled && actor.forceRenderingOff == !off, "Dissolve Burn takes over at frame zero");
                    player.Tick(3.5f);
                    Check(!handle.IsDone && actor.forceRenderingOff == !off, "Dissolve Burn holds source through tail");
                    player.Tick(0.11f);
                    Check(handle.IsDone && !actor.forceRenderingOff, "Dissolve Burn restores on completion");
                    if (off) continue;

                    tl.ActorToSurface = Matrix4x4.identity;
                    using var surface = new PixelFxSurface(tl, false);
                    byte[] Frame(int frame, PixelFxRenderPass pass)
                    {
                        surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                        return surface.Texture.GetRawTextureData();
                    }
                    var first = Frame(0, PixelFxRenderPass.Front);
                    int crown = 4 * ((111 - 84) * 96 + 48);
                    Check(first[crown + 1] == 255 && first[crown + 2] == 255 && first[crown + 3] == 255,
                        "Dissolve Burn preserves custom sprite colors");
                    var smoke = Frame(75, PixelFxRenderPass.Back);
                    Check(smoke.Any(b => b != 0) == (quality == PixelFxQuality.Full), "Dissolve Burn rear smoke only in Full");
                    Check(Frame(0, PixelFxRenderPass.Back).All(b => b == 0) &&
                        first.SequenceEqual(Frame(0, PixelFxRenderPass.Front)) &&
                        smoke.SequenceEqual(Frame(75, PixelFxRenderPass.Back)), "Dissolve Burn rewind and layer order");
                }
                context.Quality = PixelFxQuality.Full;
                var active = player.Play(PixelFxLibrary.DissolveBurn, context: context);
                player.Tick(1);
                active.Stop();
                Check(active.WasStopped && !actor.forceRenderingOff, "Dissolve Burn restores on stop");
                texture.Apply(false, true);
                active = player.Play(PixelFxLibrary.DissolveBurn, context: context);
                Check(!actor.forceRenderingOff, "Dissolve Burn keeps unreadable source visible");
                active.Stop();
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateDisintegrate()
        {
            var obj = new GameObject("Disintegrate validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Subject", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(8, 16, TextureFormat.RGBA32, false);
            texture.SetPixels(Enumerable.Repeat(Color.red, 128).ToArray());
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 8, 16), new Vector2(0.5f, 0), 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            var context = new PixelFxContext { Binding = new PixelFxActorBinding(actor, PixelFxLayer.Middle) };
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    context.Quality = quality;
                    var timeline = new PixelFxTimeline(PixelFxLibrary.Disintegrate, null, context);
                    bool off = quality == PixelFxQuality.Off;
                    var handle = player.Play(PixelFxLibrary.Disintegrate, context: context);
                    Check(handle.Duration == 3.4f && timeline.SurfaceCount == (off ? 0 : 1), "Disintegrate duration and surfaces");
                    player.Tick(9f / 30);
                    Check(!actor.forceRenderingOff, "Disintegrate source visible through frame 9");
                    player.Tick(1f / 30);
                    Check(actor.enabled && actor.forceRenderingOff == !off, "Disintegrate handoff at frame 10");
                    player.Tick(3);
                    Check(!handle.IsDone && actor.forceRenderingOff == !off, "Disintegrate empty tail");
                    player.Tick(0.1f);
                    Check(handle.IsDone && !actor.forceRenderingOff, "Disintegrate restores on completion");
                    if (off) continue;

                    using var playback = new PixelFxPlayer.Playback(timeline, null, obj.transform, "Default", 0);
                    playback.Time = 1;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Disintegrate custom sprite");
                    playback.Time = 0.2f;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Disintegrate rewind releases source");
                    actor.sprite = null;
                    playback.Time = 0.8f;
                    playback.Draw();
                    Check(!actor.forceRenderingOff, "Disintegrate missing sprite");
                    actor.sprite = sprite;
                    playback.Draw();
                    Check(actor.forceRenderingOff, "Disintegrate resumes on readable sprite");
                }
                context.Quality = PixelFxQuality.Full;
                var active = player.Play(PixelFxLibrary.Disintegrate, context: context);
                player.Tick(1);
                active.Stop();
                Check(active.WasStopped && !actor.forceRenderingOff, "Disintegrate cancellation");
                texture.Apply(false, true);
                active = player.Play(PixelFxLibrary.Disintegrate, context: context);
                player.Tick(1);
                Check(!actor.forceRenderingOff, "Disintegrate leaves unreadable sprites visible");
                active.Stop();
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateCoinDrop()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.CoinDrop, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3 && timeline.SurfaceCount == (off ? 0 : 1), "Coin Drop timing and surfaces");
                Check(timeline.Settings.coinCount == 7 && timeline.Settings.cloudPalette.Length == 4, "Coin Drop defaults");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var launch = Frame(11);
                var bounce = Frame(23);
                var floor = Frame(45, PixelFxRenderPass.Back);
                var settled = Frame(45, PixelFxRenderPass.Front);
                Check(launch.Skip(4 * 160 * 48).Any(b => b != 0) && !launch.SequenceEqual(bounce),
                    "Coin Drop flight and bounce");
                Check(floor.Any(b => b != 0) && settled.Any(b => b != 0) &&
                    Frame(11, PixelFxRenderPass.Back).All(b => b == 0), "Coin Drop floor light after landing");
                Check(Frame(18, PixelFxRenderPass.Back).Any(b => b != 0) == (quality == PixelFxQuality.Full),
                    "Coin Drop first landing dust only in Full");
                Check(Frame(80, PixelFxRenderPass.Back).All(b => b == 0) &&
                    Frame(89).Any(b => b != 0) == (quality == PixelFxQuality.Full), "Coin Drop exit and residual stars");
                Check(bounce.SequenceEqual(Frame(23)) && launch.SequenceEqual(Frame(11)) &&
                    settled.SequenceEqual(Frame(45, PixelFxRenderPass.Front)), "Coin Drop deterministic replay");
            }
        }

        private static void ValidateVoidOrb()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.VoidOrb, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3.2f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Void Orb timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                int core = 4 * ((159 - 88) * 168 + 84);
                var start = Frame(0);
                var back = Frame(19, PixelFxRenderPass.Back);
                var front = Frame(19, PixelFxRenderPass.Front);
                var first = Frame(19);
                var second = Frame(65);
                Check(back[core + 3] == 0 && front[core + 3] == 255 &&
                    first[core] == 6 && first[core + 1] == 4 && first[core + 2] == 11 &&
                    second[core] == 6 && second[core + 1] == 4 && second[core + 2] == 11,
                    "Void Orb opaque core stays dark through both pulses");
                Check(!back.SequenceEqual(Frame(40, PixelFxRenderPass.Back)) && !first.SequenceEqual(second),
                    "Void Orb animated vortex and lensing");
                Check(start.SequenceEqual(Frame(96)) && front.SequenceEqual(Frame(19, PixelFxRenderPass.Front)),
                    "Void Orb seam and reverse seek");
            }
        }

        private static void ValidateSoulDrain()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.SoulDrain, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3.2f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Soul Drain timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var start = Frame(0);
                var back = Frame(30, PixelFxRenderPass.Back);
                var front = Frame(30, PixelFxRenderPass.Front);
                int source = 4 * ((119 - 26) * 208 + 140);
                int crystal = 4 * ((119 - 55) * 208 + 46);
                var rear = Frame(0, PixelFxRenderPass.Back);
                var vessel = Frame(0, PixelFxRenderPass.Front);
                Check(rear[source + 3] == 255 && vessel[source + 3] == 0, "Soul Drain rear funnel origin");
                Check(vessel[crystal + 3] == 255 && vessel[crystal] < 128 &&
                    Frame(48, PixelFxRenderPass.Front)[crystal] == 255, "Soul Drain crystal pulses on arrival");
                Check(!back.SequenceEqual(Frame(36, PixelFxRenderPass.Back)) &&
                    !front.SequenceEqual(Frame(36, PixelFxRenderPass.Front)), "Soul Drain dashes and souls move");
                Check(start.SequenceEqual(Frame(96)) && front.SequenceEqual(Frame(30, PixelFxRenderPass.Front)),
                    "Soul Drain loop seam and reverse seek");
            }
        }

        private static void ValidateShadowTendrils()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.ShadowTendrils, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3.2f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Shadow Tendrils timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                int feet = 4 * ((129 - 106) * 208 + 104) + 3;
                int far = 4 * ((129 - 77) * 208 + 100) + 3;
                int near = 4 * ((129 - 91) * 208 + 105) + 3;
                Check(Frame(0).All(b => b == 0) && Frame(4, PixelFxRenderPass.Back)[feet] == 255 &&
                    Frame(4, PixelFxRenderPass.Front)[feet] == 0, "Shadow Tendrils pool opens at the feet");
                var back = Frame(21, PixelFxRenderPass.Back);
                var front = Frame(21, PixelFxRenderPass.Front);
                Check(back[far] == 255 && front[far] == 0 && front[near] == 255 && back[near] < 255,
                    "Shadow Tendrils far and near rows straddle the actor");
                Check(Frame(88, PixelFxRenderPass.Back).Any(b => b != 0) &&
                    Frame(88, PixelFxRenderPass.Front).All(b => b == 0) && Frame(89).All(b => b == 0),
                    "Shadow Tendrils rear glow outlasts the foreground");
                Check(Frame(95).All(b => b == 0) && front.SequenceEqual(Frame(21, PixelFxRenderPass.Front)),
                    "Shadow Tendrils clears and rewinds");
            }
        }

        private static void ValidateShadowFlames()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.ShadowFlames, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 2.4f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Shadow Flames timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var start = Frame(0);
                var back = Frame(0, PixelFxRenderPass.Back);
                var front = Frame(0, PixelFxRenderPass.Front);
                int floor = 4 * ((111 - 102) * 104 + 52);
                Check(back[floor + 3] == 255 && front[floor + 3] < 255, "Shadow Flames scorch behind the actor");
                int core = 4 * ((111 - 98) * 104 + 52);
                Check(front[core] == 6 && front[core + 1] == 4 && front[core + 2] == 11 && front[core + 3] == 255 &&
                    start[core] == 6 && start[core + 1] == 4 && start[core + 2] == 11,
                    "Shadow Flames dark core excludes ground and flame light");
                Check(!start.SequenceEqual(Frame(36)), "Shadow Flames moving tongues");
                Check(back.Skip(4 * 104 * 60).Any(b => b != 0) == (quality == PixelFxQuality.Full),
                    "Shadow Flames smoke only in Full");
                Check(start.SequenceEqual(Frame(72)) && back.SequenceEqual(Frame(0, PixelFxRenderPass.Back)),
                    "Shadow Flames seam and reverse seek");
            }
        }

        private static void ValidateNecroSkulls()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.NecroSkulls, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3 && timeline.SurfaceCount == (off ? 0 : 1),
                    "Necro Skulls timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                int rim = 4 * ((115 - 50) * 136 + 109) + 3;
                int flame = 4 * ((115 - 66) * 136 + 68);
                var start = Frame(0);
                var front = Frame(0, PixelFxRenderPass.Front);
                Check(front[rim] == 255 && Frame(0, PixelFxRenderPass.Back)[rim] == 0 &&
                    Frame(18, PixelFxRenderPass.Back)[rim] == 255 && Frame(18, PixelFxRenderPass.Front)[rim] == 0,
                    "Necro Skulls changes depth at the right edge of the orbit");
                Check(front[flame] == 255 && front[flame + 1] == 255 && front[flame + 2] == 255,
                    "Necro Skulls white flame core");
                Check(!start.SequenceEqual(Frame(45)) && start.SequenceEqual(Frame(90)) &&
                    front.SequenceEqual(Frame(0, PixelFxRenderPass.Front)), "Necro Skulls loop and reverse seek");
            }
        }

        private static void ValidateLifeSteal()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.LifeSteal, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 2.2f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Life Steal duration and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                int hit = 4 * ((99 - 68) * 184 + 140);
                var wound = Frame(0, PixelFxRenderPass.Back);
                var flash = Frame(0, PixelFxRenderPass.Front);
                Check(wound[hit + 3] == 127 && flash[hit] == 255 && flash[hit + 3] == 255,
                    "Life Steal target wound behind the white flash");
                var returning = Frame(24, PixelFxRenderPass.Front);
                Check(returning.Any(b => b != 0) && Frame(45).Any(b => b != 0) == (quality == PixelFxQuality.Full),
                    "Life Steal orbs and Full embers without an actor");
                Check(Frame(65).All(b => b == 0) && returning.SequenceEqual(Frame(24, PixelFxRenderPass.Front)),
                    "Life Steal clears and rewinds");

                var preview = new PixelFxTimeline(PixelFxLibrary.LifeSteal, null, context, previewActor: true);
                using var dummy = new PixelFxSurface(preview, false);
                dummy.Draw(PixelFxStage.Single, 0, 1);
                int head = 4 * ((99 - 56) * 184 + 36);
                var initial = dummy.Texture.GetRawTextureData();
                dummy.Draw(PixelFxStage.Single, 32f / 30, 1);
                var fed = dummy.Texture.GetRawTextureData();
                Check(initial[head + 3] == 255 && fed[head] > initial[head],
                    "Life Steal tints the preview caster after absorption");
            }
        }

        private static void ValidateHexSigil()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.HexSigil, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 4.2f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Hex Sigil duration and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                int center = 4 * ((127 - 64) * 168 + 84);
                var start = Frame(0);
                var early = Frame(9, PixelFxRenderPass.Front);
                var back = Frame(60, PixelFxRenderPass.Back);
                var front = Frame(60, PixelFxRenderPass.Front);
                Check(start.All(b => b == 0) && early[center + 3] == 0 && early.Any(b => b != 0),
                    "Hex Sigil starts at the outer ring");
                Check(back[center + 3] > 0 && back[center + 3] < 255 && front[center + 3] == 255,
                    "Hex Sigil strokes in front of the rear glow");
                Check(Frame(80)[center] == 255 && Frame(105).Any(b => b != 0) == (quality == PixelFxQuality.Full),
                    "Hex Sigil white flare and Full debris");
                Check(Frame(125).All(b => b == 0) && front.SequenceEqual(Frame(60, PixelFxRenderPass.Front)),
                    "Hex Sigil clears and rewinds");
            }
        }

        private static void ValidateGraspingHands()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.GraspingHands, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3.1f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Grasping Hands duration and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                int Alpha(int x, int y) => 4 * ((115 - y) * 200 + x) + 3;
                Check(Frame(0).All(b => b == 0) && Frame(9, PixelFxRenderPass.Back)[Alpha(100, 100)] == 255,
                    "Grasping Hands pool opens at the foot anchor");
                var back = Frame(24, PixelFxRenderPass.Back);
                var front = Frame(24, PixelFxRenderPass.Front);
                Check(back[Alpha(86, 43)] == 255 && front[Alpha(75, 57)] == 255 &&
                    back[Alpha(100, 100)] == 255 && front[Alpha(100, 100)] == 0, "Grasping Hands split at the pool");
                Check(Frame(80, PixelFxRenderPass.Front).Any(b => b != 0) == (quality == PixelFxQuality.Full),
                    "Grasping Hands lingering ink only in Full");
                Check(Frame(92).All(b => b == 0) && front.SequenceEqual(Frame(24, PixelFxRenderPass.Front)) &&
                    back.SequenceEqual(Frame(24, PixelFxRenderPass.Back)), "Grasping Hands clears and rewinds");
            }
        }

        private static void ValidateEclipse()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.Eclipse, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 4 && timeline.SurfaceCount == (off ? 0 : 1), "Eclipse timing and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                int Pixel(int x, int y) => 4 * ((143 - y) * 160 + x);
                int center = Pixel(80, 72), bead = Pixel(94, 59), ray = Pixel(120, 72);
                var start = Frame(0);
                var back = Frame(0, PixelFxRenderPass.Back);
                var front = Frame(0, PixelFxRenderPass.Front);
                Check(back[center + 3] > 0 && start[center] == 6 && start[center + 1] == 4 &&
                    start[center + 2] == 11 && start[center + 3] == 255, "Eclipse moon blocks the rear glow");
                Check(front[bead] == 255 && front[bead + 3] == 255 && front[ray + 3] == 22 &&
                    Frame(30, PixelFxRenderPass.Front)[ray + 3] == 0, "Eclipse bead pulse");
                Check(!start.SequenceEqual(Frame(119)) && start.SequenceEqual(Frame(120)) &&
                    back.SequenceEqual(Frame(0, PixelFxRenderPass.Back)), "Eclipse loop and reverse seek");
            }
        }

        private static void ValidateDarkExplosion()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.DarkExplosion, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3.8f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Dark Explosion duration and surfaces");
                if (off) continue;

                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                int center = 4 * ((247 - 152) * 280 + 140);
                var flash = Frame(15);
                var star = Frame(16, PixelFxRenderPass.Front);
                Check(flash[center] == 255 && star[center] == 6 && star[center + 1] == 4 &&
                    star[center + 2] == 11 && star[center + 3] == 255, "Dark Explosion star cuts through the flash");
                var burn = Frame(32);
                Check(burn[center] == 6 && Frame(56)[center] == 255, "Dark Explosion collapse and final glint");
                Check(Frame(113, PixelFxRenderPass.Back).Any(b => b != 0) == (quality == PixelFxQuality.Full) &&
                    Frame(113, PixelFxRenderPass.Front).All(b => b == 0), "Dark Explosion residual smoke");
                Check(burn.SequenceEqual(Frame(32)), "Dark Explosion rewind");
            }
        }

        private static void ValidateCurse()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.Curse, null, context);
                bool off = quality == PixelFxQuality.Off;
                Check(timeline.Duration == 3.4f && timeline.SurfaceCount == (off ? 0 : 1),
                    "Curse duration and surfaces");
                if (off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }
                int crown = 4 * ((123 - 43) * 112 + 56);
                var stamp = Frame(17, PixelFxRenderPass.Front);
                Check(stamp[crown] == 255 && stamp[crown + 3] == 255, "Curse white stamp without a mask");
                var burn = Frame(36);
                Check(burn[crown + 3] == 255 && burn[crown] < 255, "Curse bone under glow");
                Check(Frame(36, PixelFxRenderPass.Back).Any(b => b != 0) == (quality == PixelFxQuality.Full),
                    "Curse decorative smoke only in Full");
                Check(Frame(101).All(b => b == 0) && burn.SequenceEqual(Frame(36)), "Curse clears and rewinds");
                var preview = new PixelFxTimeline(PixelFxLibrary.Curse, null, context, previewActor: true);
                using var dummy = new PixelFxSurface(preview, false);
                dummy.Draw(PixelFxStage.Single, 1.2f, 1);
                Check(!burn.SequenceEqual(dummy.Texture.GetRawTextureData()), "Curse standalone actor preview");
            }
        }

        private static void ValidateBlackHole()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.BlackHole, null, context);
                Check(timeline.Duration == 4f && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Black Hole duration and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var first = Frame(0);
                int Pixel(int x, int y) => 4 * ((131 - y) * 184 + x);
                int center = Pixel(92, 54), halo = Pixel(92, 39) + 3;
                var back = Frame(0, PixelFxRenderPass.Back);
                var front = Frame(0, PixelFxRenderPass.Front);
                Check(first[center] == 6 && first[center + 1] == 4 && first[center + 2] == 11 &&
                    first[center + 3] == 255 && front[center] == 6 && back[center + 3] > 0,
                    "Black Hole core blocks rear light");
                Check(front[halo] == 76 && Frame(30, PixelFxRenderPass.Front)[halo] == 41 &&
                    Frame(60, PixelFxRenderPass.Front)[halo] == 76, "Black Hole twin pulses");
                if (quality == PixelFxQuality.Full)
                {
                    Check(back[Pixel(92, 90) + 3] > 0 && front[Pixel(92, 90) + 3] == 0 &&
                        Frame(90, PixelFxRenderPass.Front)[Pixel(93, 97) + 3] == 255, "Black Hole actor overlap");
                }
                var rotation = Frame(23);
                Check(!first.SequenceEqual(rotation) && first.SequenceEqual(Frame(120)) &&
                    rotation.SequenceEqual(Frame(23)), "Black Hole rotation, loop and rewind");
            }
        }

        private static void ValidateTractorBeam()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.TractorBeam, null, context);
                Check(timeline.Duration == 3f && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Tractor Beam duration and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var first = Frame(0);
                // In the stock actor silhouette a rock is behind at frame 30 and another is in front at 45.
                int Alpha(byte[] data, int x, int y) => data[4 * ((131 - y) * 120 + x) + 3];
                Check(Alpha(Frame(30, PixelFxRenderPass.Back), 57, 94) == 255 &&
                    Alpha(Frame(30, PixelFxRenderPass.Front), 57, 94) < 255 &&
                    Alpha(Frame(45, PixelFxRenderPass.Back), 58, 96) == 0 &&
                    Alpha(Frame(45, PixelFxRenderPass.Front), 58, 96) == 255, "Tractor Beam rock depth");
                var lift = Frame(12);
                Check(!first.SequenceEqual(lift) && first.SequenceEqual(Frame(90))
                    && lift.SequenceEqual(Frame(12)), "Tractor Beam lift, wrap and rewind");
            }
        }

        private static void ValidateTeleporterPad()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.TeleporterPad, null, context);
                Check(timeline.Duration == 2.4f && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Teleporter Pad duration and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                var first = Frame(0);
                // Frame 30 crosses the dummy's torso. At birth the near arc overlaps the pad itself.
                var back = Frame(30, PixelFxRenderPass.Back);
                var front = Frame(30, PixelFxRenderPass.Front);
                int Alpha(byte[] data, int x, int y) => data[4 * ((103 - y) * 96 + x) + 3];
                Check(Alpha(back, 48, 57) == 255 && Alpha(front, 48, 57) < 255 &&
                    Alpha(back, 48, 68) < 255 && Alpha(front, 48, 68) == 255, "Teleporter Pad split ring");
                var lift = Frame(12);
                Check(!first.SequenceEqual(lift) && first.SequenceEqual(Frame(72))
                    && lift.SequenceEqual(Frame(12)), "Teleporter Pad lift, wrap and rewind");
            }
        }

        private static void ValidateScanner()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.Scanner, null, context, previewActor: true);
                Check(timeline.Duration == 3.2f && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Scanner duration and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                Color32 Pixel(int frame, int x, int y)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1);
                    return surface.Texture.GetPixels32()[(77 - y) * 112 + x];
                }

                // Reference samples at seed 22, using the stock actor and top-left coordinates.
                Check(Pixel(9, 26, 16).r == 255 && Pixel(30, 42, 37).r == 255, "Scanner lock and scan line");
                Check(Pixel(53, 67, 18).r == 255 && Pixel(53, 92, 31).g == 255, "Scanner OK readout");
                Check(Pixel(95, 67, 18).a == 0 && Pixel(30, 65, 31).g == 240, "Scanner release and rewind");
            }
        }

        private static void ValidateGlitch()
        {
            var context = new PixelFxContext { Quality = PixelFxQuality.Full };
            var timeline = new PixelFxTimeline(PixelFxLibrary.Glitch, null, context, previewActor: true);
            using var preview = new PixelFxSurface(timeline, false);
            byte[] Frame(int frame)
            {
                preview.Draw(PixelFxStage.Single, frame / 30f, 1);
                return preview.Texture.GetRawTextureData();
            }

            // Stock actor, seed 7. The first two bursts exchange red and cyan.
            int pixel = ((63 - 16) * 88 + 41) * 4;
            var first = Frame(0);
            var split = Frame(10);
            Check(split[pixel] == 46 && split[pixel + 1] == 242 && Frame(34)[pixel] == 255,
                "Glitch opposite channel splits");
            Check(Frame(52)[pixel - 8] == 255 && Frame(63)[pixel - 5] == 0 &&
                first.SequenceEqual(Frame(72)) && split.SequenceEqual(Frame(10)), "Glitch third burst, loop and rewind");

            var obj = new GameObject("Glitch validation", typeof(PixelFxPlayer));
            var actor = new GameObject("Glitch source", typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            var texture = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.red);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero, 32, 0, SpriteMeshType.FullRect);
            actor.sprite = sprite;
            context.Binding = new PixelFxActorBinding(actor, PixelFxLayer.Upper);
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                var a = player.Play(PixelFxLibrary.Glitch, context: context);
                var b = player.Play(PixelFxLibrary.Glitch, context: context);
                a.Stop();
                Check(actor.enabled && actor.forceRenderingOff, "Glitch overlapping replacement");
                player.Tick(b.Duration);
                Check(b.IsDone && !actor.forceRenderingOff, "Glitch restores source on completion");
                context.Quality = PixelFxQuality.Simplified;
                var c = player.Play(PixelFxLibrary.Glitch, context: context);
                Check(actor.forceRenderingOff, "Glitch simplified replacement");
                actor.sprite = null;
                player.Tick(0);
                Check(!actor.forceRenderingOff, "Glitch releases missing frame");
                actor.sprite = sprite;
                player.Tick(0);
                Check(actor.forceRenderingOff, "Glitch resumes after sprite change");
                c.Stop();
                Check(!actor.forceRenderingOff, "Glitch restores source on stop");
                context.Quality = PixelFxQuality.Off;
                var off = player.Play(PixelFxLibrary.Glitch, context: context);
                Check(!actor.forceRenderingOff && off.Duration == 2.4f, "Glitch Off leaves the actor visible");
                off.Stop();

                var mixed = new PixelFxActorReplacement(ActorReplacementMode.WithEffect);
                var overlay = obj.AddComponent<SpriteRenderer>();
                actor.color = Color.blue;
                mixed.Display(actor, overlay, true);
                Check(actor.forceRenderingOff && overlay.enabled && overlay.color == Color.white,
                    "Mixed replacement leaves independent light untinted");
                mixed.Display(actor, overlay, false);
                Check(!actor.forceRenderingOff && overlay.enabled, "Return sprite while light continues");
                actor.forceRenderingOff = true;
                mixed.Display(actor, overlay, true);
                mixed.Release();
                Check(actor.forceRenderingOff && overlay.enabled, "Respect an already hidden sprite");
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(actor.gameObject);
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ValidateForceField()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var timeline = new PixelFxTimeline(PixelFxLibrary.ForceField, null, new PixelFxContext { Quality = quality });
                Check(timeline.Duration == 2.4f && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Force Field cycle and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                // Seed 5, PNG coordinates from the top left.
                byte Alpha(byte[] data, int x, int y) => data[4 * ((103 - y) * 184 + x) + 3];
                var first = Frame(0);
                var back = Frame(0, PixelFxRenderPass.Back);
                var front = Frame(0, PixelFxRenderPass.Front);
                Check(Alpha(back, 76, 78) == 255 && Alpha(front, 76, 78) < 255 &&
                    Alpha(back, 76, 89) < 255 && Alpha(front, 76, 89) == 255, "Force Field split ground ring");
                Check(Alpha(Frame(10), 169, 51) == 255 && Alpha(Frame(12), 97, 62) < 255 &&
                    Alpha(Frame(13), 97, 62) == 255, "Force Field high tracer and heavy hit");
                var cracked = Frame(16);
                Check(Alpha(Frame(42), 180, 63) == 255 && Alpha(Frame(44), 110, 75) < 255 &&
                    Alpha(Frame(45), 110, 75) == 255, "Force Field low tracer and light hit");
                Check(!first.SequenceEqual(Frame(71)) && first.SequenceEqual(Frame(72)) &&
                    cracked.SequenceEqual(Frame(16)), "Force Field loop and rewind across both hits");
            }
        }

        private static void ValidateEnergyCore()
        {
            foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
            {
                var context = new PixelFxContext { Quality = quality };
                var timeline = new PixelFxTimeline(PixelFxLibrary.EnergyCore, null, context);
                Check(timeline.Duration == 2.4f && timeline.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Energy Core cycle and surfaces");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(timeline, false);
                byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }

                // Seed 35, PNG coordinates from the top left.
                byte Alpha(byte[] data, int x, int y) => data[4 * ((99 - y) * 112 + x) + 3];
                var first = Frame(0);
                var back = Frame(0, PixelFxRenderPass.Back);
                var front = Frame(0, PixelFxRenderPass.Front);
                Check(Alpha(back, 56, 75) == 255 && Alpha(front, 56, 75) < 255 &&
                    Alpha(back, 56, 52) == 0 && Alpha(front, 56, 52) == 255, "Energy Core hoop behind and core in front");
                Check(Alpha(first, 98, 52) == 0 && Alpha(Frame(10), 98, 52) == 255 &&
                    Alpha(Frame(46), 98, 52) == 255, "Energy Core two expanding shock rings");
                var last = Frame(71);
                Check(!first.SequenceEqual(last) && first.SequenceEqual(Frame(72)) && last.SequenceEqual(Frame(71)) &&
                    front.SequenceEqual(Frame(0, PixelFxRenderPass.Front)), "Energy Core loop and reverse seek");
            }
        }

        private static void ValidateRocket()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.up };
                var rocket = new PixelFxTimeline(PixelFxLibrary.Rocket, null, context);
                Check(rocket.Duration == 1.2f && rocket.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Rocket cycle and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(rocket.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && Mathf.Approximately(angle, 90),
                    "Rocket pivot and direction");
                using var surface = new PixelFxSurface(rocket, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }

                var first = Frame(0);
                Check(surface.Texture.GetPixel(265, 33).a == 1 && surface.Texture.GetPixel(238, 33).a == 1
                    && surface.Texture.GetPixel(230, 33).a == 1, "Rocket nose, nozzle and jet");
                var last = Frame(35);
                Check(!first.SequenceEqual(last) && first.SequenceEqual(Frame(36)) && last.SequenceEqual(Frame(35)),
                    "Rocket wraps and restores the exhaust on rewind");
                var settings = rocket.Settings.Copy();
                settings.rocketSpeed = 0;
                using var still = new PixelFxSurface(new PixelFxTimeline(rocket.Id, settings, context), false);
                still.Draw(stage, 0, 1);
                Check(first.SequenceEqual(still.Texture.GetRawTextureData()) == (quality == PixelFxQuality.Simplified),
                    "Rocket drift changes the Full plume only");
                settings.paintPalette[4] = Color.green;
                using var variant = new PixelFxSurface(new PixelFxTimeline(rocket.Id, settings, context), false);
                variant.Draw(stage, 0, 1);
                Check(variant.Texture.GetPixel(265, 33).g == 1 && rocket.Settings.paintPalette[4] != Color.green,
                    "Rocket nose paint is isolated from the built-in palette");
            }
        }

        private static void ValidatePlasmaShot()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.up };
                var shot = new PixelFxTimeline(PixelFxLibrary.PlasmaShot, null, context);
                Check(shot.Duration == 0.8f && shot.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Plasma Shot cycle and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(shot.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && Mathf.Approximately(angle, 90),
                    "Plasma Shot head and direction");
                using var surface = new PixelFxSurface(shot, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }

                var first = Frame(0);
                Check(surface.Texture.GetPixel(108, 29).a == 1, "Plasma Shot solid core");
                var last = Frame(23);
                Check(!first.SequenceEqual(last) && first.SequenceEqual(Frame(24)) && last.SequenceEqual(Frame(23)),
                    "Plasma Shot wraps the corona and restores the tail on rewind");
                var settings = shot.Settings.Copy();
                settings.plasmaSpeed = 0;
                using var still = new PixelFxSurface(new PixelFxTimeline(shot.Id, settings, context), false);
                still.Draw(stage, 0, 1);
                Check(first.SequenceEqual(still.Texture.GetRawTextureData()) == (quality == PixelFxQuality.Simplified),
                    "Plasma Shot speed affects only Full spark drift");
                settings.plasmaSize = PlasmaShotEffect.MaxSize;
                using var large = new PixelFxSurface(new PixelFxTimeline(shot.Id, settings, context), false);
                large.Draw(stage, 0, 1);
                Check(!still.Texture.GetRawTextureData().SequenceEqual(large.Texture.GetRawTextureData()),
                    "Plasma Shot core size affects both visible qualities");
            }
        }

        private static void ValidateLaserBolt()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.up };
                var bolt = new PixelFxTimeline(PixelFxLibrary.LaserBolt, null, context);
                Check(bolt.Duration == 0.5f && bolt.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Laser Bolt cycle and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(bolt.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && Mathf.Approximately(angle, 90),
                    "Laser Bolt head and facing");
                using var surface = new PixelFxSurface(bolt, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }
                var start = Frame(0);
                var last = Frame(14);
                Check(!start.SequenceEqual(last) && start.SequenceEqual(Frame(15)) && last.SequenceEqual(Frame(14)),
                    "Laser Bolt loop and reverse seek");
                var settings = bolt.Settings.Copy();
                settings.seed = 17;
                using var reseeded = new PixelFxSurface(new PixelFxTimeline(bolt.Id, settings, context), false);
                reseeded.Draw(stage, 0, 1);
                Check(start.SequenceEqual(reseeded.Texture.GetRawTextureData()) == (quality == PixelFxQuality.Simplified),
                    "Laser Bolt seeded dashes only appear in Full");
                settings.laserLength = 80;
                using var longer = new PixelFxSurface(new PixelFxTimeline(bolt.Id, settings, context), false);
                longer.Draw(stage, 0, 1);
                Check(longer.Texture.GetPixel(32, 15).a == 1 && longer.Texture.GetPixel(109, 15).a == 1,
                    "Laser Bolt length extends the beam behind its fixed head");
            }
        }

        private static void ValidateEnergyDisc()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Quality = quality, Position = Target, Direction = Vector2.up };
                var disc = new PixelFxTimeline(PixelFxLibrary.EnergyDisc, null, context);
                Check(disc.Duration == 0.5f && disc.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Energy Disc cycle and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(disc.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && Mathf.Approximately(angle, 90),
                    "Energy Disc follows the supplied hub and direction");
                using var surface = new PixelFxSurface(disc, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }
                var start = Frame(0);
                var last = Frame(14);
                Check(surface.Texture.GetPixel(99, 33).r == 1 && surface.Texture.GetPixel(84, 18).r == 1,
                    "Energy Disc leading edges stay white at frame 14");
                Check(!start.SequenceEqual(last) && start.SequenceEqual(Frame(15)) && last.SequenceEqual(Frame(14)),
                    "Energy Disc loop and reverse seek");
                var settings = disc.Settings.Copy();
                bool MatchesStart()
                {
                    using var other = new PixelFxSurface(new PixelFxTimeline(disc.Id, settings, context), false);
                    other.Draw(stage, 0, 1);
                    return start.SequenceEqual(other.Texture.GetRawTextureData());
                }
                settings.discSpeed = 0;
                Check(MatchesStart() == (quality == PixelFxQuality.Simplified), "Only Full draws drifting disc sparks");
                settings.discSpeed = disc.Settings.discSpeed;
                settings.discTeeth = 5;
                Check(!MatchesStart(), "Energy Disc tooth count changes the silhouette");
                settings.discTeeth = disc.Settings.discTeeth;
                settings.discRadius = 14;
                Check(!MatchesStart(), "Energy Disc radius changes the silhouette");
            }
        }

        private static void ValidateHomingMissile()
        {
            var actor = new GameObject("Missile target", typeof(SpriteRenderer));
            try
            {
                var renderer = actor.GetComponent<SpriteRenderer>();
                foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
                {
                    actor.transform.position = Target;
                    var context = new PixelFxContext
                    {
                        Quality = quality, Direction = Vector2.down,
                        Binding = new PixelFxActorBinding(renderer, PixelFxLayer.Middle, actor.transform),
                    };
                    var missile = new PixelFxTimeline(PixelFxLibrary.HomingMissile, null, context);
                    Check(missile.Duration == 3.8f && missile.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                        "Homing Missile timing and surfaces");
                    if (quality == PixelFxQuality.Off) continue;
                    actor.transform.position += Vector3.right;
                    Check(missile.Sample(1.2f, 0, out var stage, out _, out var point, out var angle, out _)
                        && missile.IsLayered(stage) && point == Target && angle == 0, "Missile locks the initial target point");
                    using var surface = new PixelFxSurface(missile, false);
                    byte[] Frame(int frame, PixelFxRenderPass pass = PixelFxRenderPass.Combined)
                    {
                        surface.Draw(stage, frame / 30f, 1, pass);
                        return surface.Texture.GetRawTextureData();
                    }
                    Check(!Frame(34, PixelFxRenderPass.Back).Any(b => b != 0), "No scorch before impact");
                    var approach = Frame(34);
                    Check(approach.Any(b => b != 0), "Missile visible on approach");
                    var hit = Frame(35);
                    Check(surface.Texture.GetPixel(160, 25).a == 1, "Missile flash reaches the target");
                    var back = Frame(38, PixelFxRenderPass.Back);
                    var front = Frame(38, PixelFxRenderPass.Front);
                    Check(back.Any(b => b != 0) && front.Any(b => b != 0) && !back.SequenceEqual(front),
                        "Missile impact spans both sides of the actor");
                    Check(!Frame(114).Any(b => b != 0), "Missile clears by completion");
                    Check(hit.SequenceEqual(Frame(35)) && approach.SequenceEqual(Frame(34)), "Missile rewind across impact");
                }
            }
            finally { Object.DestroyImmediate(actor); }
        }

        private static void ValidateSignalFlare()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Position = Target, Direction = Vector2.down, Quality = quality };
                var flare = new PixelFxTimeline(PixelFxLibrary.SignalFlare, null, context);
                Check(flare.Duration == 5 && flare.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Signal Flare duration and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(flare.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && angle == 0, "Signal Flare stays upright");
                using var surface = new PixelFxSurface(flare, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }
                var launch = Frame(0);
                Check(surface.Texture.GetPixel(76, 5).a == 1, "Signal Flare launch at ground level");
                var burst = Frame(26);
                Check(surface.Texture.GetPixel(77, 155).a == 1, "Signal Flare burst at default height");
                Check(Frame(118).Any(b => b != 0), "Signal Flare star just before burnout");
                Check(Frame(120).Any(b => b != 0) == (quality == PixelFxQuality.Full), "Only Full leaves smoke after burnout");
                Check(!Frame(150).Any(b => b != 0), "Signal Flare clears by five seconds");
                Check(burst.SequenceEqual(Frame(26)) && launch.SequenceEqual(Frame(0)), "Signal Flare deterministic rewind");
            }
        }

        private static void ValidateCannonShot()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var context = new PixelFxContext { Position = Target, Direction = Vector2.left, Quality = quality };
                var shot = new PixelFxTimeline(PixelFxLibrary.CannonShot, null, context);
                Check(Mathf.Approximately(shot.Duration, 3.8f) && shot.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Cannon Shot duration and surface count");
                if (quality == PixelFxQuality.Off) continue;
                Check(shot.Sample(0, 0, out var stage, out _, out var point, out var angle, out _)
                    && stage == PixelFxStage.Single && point == Target && angle == 0 && shot.HitSide == -1,
                    "Cannon Shot stays upright when facing left");
                using var surface = new PixelFxSurface(shot, false);
                byte[] Frame(int frame)
                {
                    surface.Draw(stage, frame / 30f, 1);
                    return surface.Texture.GetRawTextureData();
                }
                var flash = Frame(0);
                Check(surface.Texture.GetPixel(55, 26).a == 1, "Cannon Shot muzzle flash");
                var arc = Frame(6);
                Check(surface.Texture.GetPixel(114, 40).a == 1, "Cannon Shot ball above muzzle");
                Check(Frame(30).Any(b => b != 0) == (quality == PixelFxQuality.Full), "Cannon Shot lingering smoke");
                Check(!Frame(113).Any(b => b != 0), "Cannon Shot clears before completion");
                Check(arc.SequenceEqual(Frame(6)) && flash.SequenceEqual(Frame(0)), "Cannon Shot deterministic rewind");
            }
        }

        private static void ValidateArrowShot()
        {
            var context = new PixelFxContext { Quality = PixelFxQuality.Full };
            var shot = new PixelFxTimeline(PixelFxLibrary.ArrowShot, null, context);
            Check(Mathf.Abs(shot.Duration - 1.9f) < 0.00001f, "Arrow Shot reference duration");
            Check(!shot.Sample(16f / 30, 0, out _, out _, out _, out _, out _), "Arrow Shot waits for release");
            Check(shot.Sample(24f / 30, 0, out var stage, out _, out var origin, out _, out _)
                && stage == PixelFxStage.Flight && origin == Vector3.zero, "Arrow Shot final flight frame");
            Check(shot.Sample(25f / 30, 0, out stage, out _, out origin, out _, out _)
                && stage == PixelFxStage.Impact && origin == Vector3.zero, "Arrow Shot first spark frame");
            context.Direction = Vector2.left;
            var left = new PixelFxTimeline(PixelFxLibrary.ArrowShot, null, context);
            Check(left.Hits[0].Position == new Vector3(-180, 28) / 32, "Left-facing arrow stays above the feet");
            context.LaunchPoint = context.LandingPoint = Target;
            var zero = new PixelFxTimeline(PixelFxLibrary.ArrowShot, null, context);
            Check(zero.FlightTime == 0 && zero.Sample(zero.CastTime, 0, out stage, out _, out _, out _, out _)
                && stage == PixelFxStage.Impact, "Arrow Shot zero distance");
        }

        private static void ValidateStages()
        {
            var hits = new[] { new PixelFxHit(Target), new PixelFxHit(Target + Vector3.up * 2, 0.5f) };
            var context = new PixelFxContext { LandingPoint = Target, Hits = hits };
            var timeline = new PixelFxTimeline(PixelFxLibrary.FireballThrow, null, context);
            Check(Mathf.Abs(timeline.FlightTime - 0.46f) < 0.001f, "Reference flight time");
            Check(timeline.Sample(0.5f, 0, out var stage, out _, out _, out _, out _) && stage == PixelFxStage.Cast, "Cast");
            Check(timeline.Sample(1.18f, 0, out stage, out _, out var mid, out _, out _) && stage == PixelFxStage.Flight
                && Mathf.Abs(mid.x - Target.x / 2) < 0.01f, "Flight midpoint");
            hits[1] = new PixelFxHit(Vector3.zero);
            Check(timeline.Sample(1.5f, 1, out stage, out _, out var hit, out _, out float strength)
                && stage == PixelFxStage.Impact && strength == 0.5f && hit.y == 2, "Impact snapshot");
            using var primary = new PixelFxSurface(timeline, false);
            using var secondary = new PixelFxSurface(timeline, false);
            primary.Draw(PixelFxStage.Impact, 0.12f, 1);
            secondary.Draw(PixelFxStage.Impact, 0.12f, 0.5f);
            Check(AlphaSum(primary.Texture) > AlphaSum(secondary.Texture), "Primary impact is visually stronger");
            context.LandingPoint = Target * 2;
            var far = new PixelFxTimeline(PixelFxLibrary.FireballThrow, null, context);
            Check(Mathf.Abs(far.FlightTime - timeline.FlightTime * 2) < 0.001f, "Distance scales time");
            context.LandingPoint = Vector3.zero;
            var zero = new PixelFxTimeline(PixelFxLibrary.FireballThrow, null, context);
            Check(zero.FlightTime == 0 && zero.Sample(zero.CastTime, 0, out stage, out _, out _, out _, out _)
                && stage == PixelFxStage.Impact, "Zero-distance transition");
        }

        private static long AlphaSum(Texture2D texture)
        {
            var bytes = texture.GetRawTextureData<byte>();
            long sum = 0;
            for (int i = 3; i < bytes.Length; i += 4) sum += bytes[i];
            return sum;
        }

        private static void ValidateMeteorCall()
        {
            var caster = new GameObject("Caster", typeof(SpriteRenderer));
            var target = new GameObject("Target", typeof(SpriteRenderer));
            try
            {
                var a = caster.GetComponent<SpriteRenderer>();
                var b = target.GetComponent<SpriteRenderer>();
                var landing = target.transform.position = new Vector3(-4, 1);
                var context = new PixelFxContext
                {
                    Direction = Vector2.left, Quality = PixelFxQuality.Full,
                    CastBinding = new PixelFxActorBinding(a, PixelFxLayer.Middle, caster.transform),
                    Binding = new PixelFxActorBinding(b, PixelFxLayer.Middle, target.transform),
                };
                var move = new PixelFxTimeline(PixelFxLibrary.MeteorCall, null, context);
                caster.transform.position = Vector3.up;
                target.transform.position = Vector3.right;
                Check(move.SurfaceCount == 2 && !move.Sample(1.42f, 1, out _, out _, out _, out _, out _),
                    "Meteor Call waits for drop");
                Check(move.Sample(2.1f, 0, out var cast, out _, out var start, out _, out _)
                    && cast == PixelFxStage.Cast && start == caster.transform.position
                    && move.BindingFor(cast, 0).Actor == a, "Meteor Call follows caster");
                Check(move.Sample(2.1f, 1, out var impact, out _, out var origin, out _, out _)
                    && impact == PixelFxStage.Impact && origin + Vector3.left * (170f / 32) == landing
                    && move.BindingFor(impact, 1).Actor == b, "Meteor Call locks mirrored landing");
                Check(!move.Sample(4, 0, out _, out _, out _, out _, out _)
                    && move.Sample(4, 1, out _, out _, out _, out _, out _), "Meteor Call crater outlasts circle");
                foreach (float distance in new[] { 0f, 0.5f, 12f })
                {
                    var point = Vector3.right * distance;
                    var aimed = new PixelFxTimeline(PixelFxLibrary.MeteorCall, null,
                        new PixelFxContext { LandingPoint = point, Quality = PixelFxQuality.Simplified });
                    Check(aimed.Duration == move.Duration
                        && aimed.Sample(1.43f, 1, out _, out _, out var pivot, out _, out _)
                        && pivot + Vector3.right * (170f / 32) == point, "Meteor Call fixed timing at distance " + distance);
                }
            }
            finally
            {
                Object.DestroyImmediate(caster);
                Object.DestroyImmediate(target);
            }
        }

        private static void ValidatePistolShots()
        {
            // Probe the three impact cores and the moving rounds independently of muzzle smoke.
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified })
            {
                var move = new PixelFxTimeline(PixelFxLibrary.PistolShots, null, new PixelFxContext { Quality = quality });
                using var surface = new PixelFxSurface(move, false);
                bool Lit(int frame, int x, int y)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1);
                    var data = surface.Texture.GetRawTextureData();
                    int pixel = (surface.Height - 1 - (surface.OriginY + y)) * surface.Width + surface.OriginX + x;
                    return data[4 * pixel + 3] == 255;
                }
                Check(!Lit(4, 32, -32), "Pistol Shots waits for first shot");
                Check(Lit(6, 103, -31) && Lit(15, 126, -31) && Lit(24, 149, -31), "Pistol Shots tracer positions");
                foreach (int frame in new[] { 8, 17, 25 })
                    Check(Lit(frame, 170, -28), "Pistol Shots hit " + frame);
                Check(!Lit(77, 170, -28), "Pistol Shots clears before completion");
            }
        }

        private static void ValidateRocketLauncher()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified })
            {
                var move = new PixelFxTimeline(PixelFxLibrary.RocketLauncher, null, new PixelFxContext { Quality = quality });
                using var surface = new PixelFxSurface(move, false);
                byte[] Frame(int frame, PixelFxRenderPass pass)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }
                Check(!Frame(17, PixelFxRenderPass.Combined).Any(b => b != 0), "Rocket Launcher waits for launch");
                var flight = Frame(31, PixelFxRenderPass.Front);
                Check(flight.Any(b => b != 0) && !Frame(31, PixelFxRenderPass.Back).Any(b => b != 0),
                    "Rocket Launcher travels entirely in front");
                Check(Frame(35, PixelFxRenderPass.Front).Any(b => b != 0)
                    && Frame(41, PixelFxRenderPass.Back).Any(b => b != 0), "Rocket Launcher split ground impact");
                Check(flight.SequenceEqual(Frame(31, PixelFxRenderPass.Front)), "Rocket Launcher rewind across impact");
            }
        }

        private static void ValidateSwordCombo()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified, PixelFxQuality.Off })
            {
                var move = new PixelFxTimeline(PixelFxLibrary.SwordCombo, null, new PixelFxContext { Quality = quality });
                Check(Mathf.Approximately(move.Duration, 2.975f) && move.SurfaceCount == (quality == PixelFxQuality.Off ? 0 : 1),
                    "Sword Combo duration and surface count");
                if (quality == PixelFxQuality.Off) continue;
                using var surface = new PixelFxSurface(move, false);
                byte[] Frame(int frame, PixelFxRenderPass pass)
                {
                    surface.Draw(PixelFxStage.Single, frame / 30f, 1, pass);
                    return surface.Texture.GetRawTextureData();
                }
                var cross = Frame(21, PixelFxRenderPass.Front);
                Check(Frame(3, PixelFxRenderPass.Front).Any(b => b != 0) && cross.Any(b => b != 0)
                    && !Frame(41, PixelFxRenderPass.Back).Any(b => b != 0), "Sword Combo foreground cuts before impact");
                var slam = Frame(42, PixelFxRenderPass.Combined);
                Check(Frame(42, PixelFxRenderPass.Back).Any(b => b != 0)
                    && Frame(42, PixelFxRenderPass.Front).Any(b => b != 0), "Sword Combo split slam");
                Frame(55, PixelFxRenderPass.Combined);
                Check(cross.SequenceEqual(Frame(21, PixelFxRenderPass.Front))
                    && slam.SequenceEqual(Frame(42, PixelFxRenderPass.Combined)), "Sword Combo rewind across cues");
            }
        }

        private static void ValidatePlayback()
        {
            var obj = new GameObject("PixelFX Validation", typeof(PixelFxPlayer));
            try
            {
                var player = obj.GetComponent<PixelFxPlayer>();
                foreach (var effect in PixelFxLibrary.Effects)
                {
                    var asset = AssetDatabase.LoadAssetAtPath<PixelFxVariant>(EffectLibraryWindow.DefaultAssetPath(effect));
                    Check(asset != null && asset.EffectId == effect.Id, "Built-in asset: " + effect.Id);
                    Check(asset.Settings.seed == effect.Defaults().seed, "Built-in settings: " + effect.Id);
                    Check(!asset.Placement.HasValue, "Built-in placement: " + effect.Id);
                    var context = new PixelFxContext { LandingPoint = Target, Quality = PixelFxQuality.Full };
                    var byId = player.Play(effect.Id, context: context);
                    int surfaceCount = obj.transform.childCount;
                    var byAsset = player.Play(asset, context);
                    Check(byId.Duration == byAsset.Duration, "Built-in playback timing: " + effect.Id);
                    player.Tick(effect.ThumbnailTime);
                    Check(surfaceCount > 0 && obj.transform.childCount == 2 * surfaceCount, "Built-in surfaces: " + effect.Id);
                    for (int i = 0; i < surfaceCount; i++)
                    {
                        var idTexture = obj.transform.GetChild(i).GetComponent<SpriteRenderer>().sprite.texture;
                        var assetTexture = obj.transform.GetChild(i + surfaceCount).GetComponent<SpriteRenderer>().sprite.texture;
                        Check(idTexture.GetRawTextureData().SequenceEqual(assetTexture.GetRawTextureData()),
                            "Built-in playback frame: " + effect.Id);
                    }
                    byId.Stop();
                    byAsset.Stop();
                }
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    var handle = player.Play(PixelFxLibrary.FireballThrow, context: new PixelFxContext { Quality = quality });
                    Check(obj.transform.childCount == (quality == PixelFxQuality.Off ? 0 : 1), "Surface count");
                    int completions = 0;
                    handle.Completed += _ => completions++;
                    player.Tick(handle.Duration);
                    Check(handle.IsDone && !handle.WasStopped && completions == 1 && obj.transform.childCount == 0, "Natural completion");
                    handle = player.Play(PixelFxLibrary.Shuriken, context: new PixelFxContext { Quality = quality });
                    handle.Stop();
                    Check(handle.IsDone && handle.WasStopped && obj.transform.childCount == 0, "Stop");
                }
            }
            finally { Object.DestroyImmediate(obj); }
        }

        private static void ValidateVariantPlacement()
        {
            var obj = new GameObject("Variant placement player", typeof(PixelFxPlayer));
            var variant = ScriptableObject.CreateInstance<PixelFxVariant>();
            var player = obj.GetComponent<PixelFxPlayer>();
            PixelFxPlayback playback = null;
            try
            {
                var origin = new Vector3(3, 4, 1);
                var offset = new Vector3(1, 2, 0.5f);
                var rotation = new Vector3(20, 30, 40);
                var scale = new Vector3(2, 0.5f, 3);
                var placement = new PixelFxPlacement(offset, rotation, scale);
                variant.Configure(PixelFxLibrary.HeavyCleave, null, placement);
                obj.transform.position = new Vector3(18, 20);
                obj.transform.localScale = Vector3.one * 3;
                var context = new PixelFxContext { Position = origin, Direction = Vector2.up };
                playback = player.Play(variant, context);
                var space = GameObject.Find("PixelFX Placement " + variant.EffectId).transform;
                var sprite = space.GetChild(0);
                var facing = Quaternion.Euler(0, 0, 90);
                Check(Vector3.Distance(sprite.position, origin + facing * offset) < 0.001f
                    && Quaternion.Angle(sprite.rotation, facing * Quaternion.Euler(rotation)) < 0.01f
                    && space.localScale == scale, "Single effect applies saved placement relative to playback facing");
                playback.Stop();
                Check(space == null, "Stop releases the placement root");

                context.Direction = Vector2.right;
                context.LandingPoint = origin + Target;
                context.Hits = new[] { new PixelFxHit(origin + Target), new PixelFxHit(origin + Target + Vector3.up, 0.5f) };
                variant.Configure(PixelFxLibrary.FireballThrow, null, placement);
                var timeline = new PixelFxTimeline(variant.EffectId, variant.Settings, context);
                playback = player.Play(variant, context);
                space = GameObject.Find("PixelFX Placement " + variant.EffectId).transform;
                var transform = Matrix4x4.TRS(origin + offset, Quaternion.Euler(rotation), scale);
                player.Tick(timeline.CastTime + timeline.FlightTime * 0.5f);
                Check(Vector3.Distance(space.GetChild(0).position, transform.MultiplyPoint3x4(Target * 0.5f)) < 0.001f,
                    "Fireball transforms the flight path");
                player.Tick(timeline.FlightTime * 0.5f + 0.1f);
                Check(Vector3.Distance(space.GetChild(0).position, transform.MultiplyPoint3x4(Target)) < 0.001f
                    && Vector3.Distance(space.GetChild(1).position, transform.MultiplyPoint3x4(Target + Vector3.up)) < 0.001f,
                    "Fireball transforms each impact in the same frame");
                player.Tick(playback.Duration);
                Check(playback.IsDone && !playback.WasStopped && space == null, "Completion releases the placement root");

                context.Quality = PixelFxQuality.Off;
                playback = player.Play(variant, context);
                Check(playback.Duration == timeline.Duration && GameObject.Find("PixelFX Placement " + variant.EffectId) == null,
                    "Off keeps timing and skips the placement root");
            }
            finally
            {
                playback?.Stop();
                Object.DestroyImmediate(variant);
                Object.DestroyImmediate(obj);
            }
        }

        private static void ValidateActorLayers()
        {
            var casterRoot = new GameObject("Layer validation caster", typeof(SortingGroup), typeof(PixelFxPlayer));
            var targetObject = new GameObject("Layer validation target", typeof(SpriteRenderer));
            var secondaryObject = new GameObject("Layer validation secondary target", typeof(SpriteRenderer));
            var player = casterRoot.GetComponent<PixelFxPlayer>();
            try
            {
                var casterObject = new GameObject("Caster sprite", typeof(SpriteRenderer));
                casterObject.transform.SetParent(casterRoot.transform, false);
                var caster = casterObject.GetComponent<SpriteRenderer>();
                var casterGroup = casterRoot.GetComponent<SortingGroup>();
                casterGroup.sortingOrder = 10;
                var target = targetObject.GetComponent<SpriteRenderer>();
                targetObject.transform.position = Target;
                target.sortingOrder = 20;
                var secondary = secondaryObject.GetComponent<SpriteRenderer>();
                secondaryObject.transform.position = Target + Vector3.up;
                secondary.sortingOrder = 30;

                var groundPoint = new GameObject("Foot anchor").transform;
                groundPoint.SetParent(casterObject.transform, false);
                groundPoint.localPosition = Vector3.down;
                var handle = player.Play(PixelFxLibrary.HitSpark, context: new PixelFxContext
                {
                    Binding = new PixelFxActorBinding(caster, PixelFxLayer.Lower, groundPoint, follow: false)
                });
                var ground = LayerRenderers(9).Single();
                casterRoot.transform.position = Vector3.up;
                player.Tick(0.06f);
                Check(ground.transform.position == Vector3.down, "Lower uses the snapshotted foot anchor and sorts outside the group");
                handle.Stop();
                casterRoot.transform.position = Vector3.zero;

                var context = new PixelFxContext
                {
                    Direction = Vector2.left,
                    CastBinding = new PixelFxActorBinding(caster, PixelFxLayer.Middle, caster.transform),
                    LandingPoint = Target,
                    Hits = new[]
                    {
                        new PixelFxHit(Target, 1, new PixelFxActorBinding(target, PixelFxLayer.Upper, target.transform)),
                        new PixelFxHit(Target + Vector3.up, 0.5f,
                            new PixelFxActorBinding(secondary, PixelFxLayer.Upper, secondary.transform))
                    }
                };
                foreach (PixelFxQuality quality in Enum.GetValues(typeof(PixelFxQuality)))
                {
                    casterRoot.transform.position = Vector3.zero;
                    context.Quality = quality;
                    handle = player.Play(PixelFxLibrary.FireballThrow, context: context);
                    var timeline = new PixelFxTimeline(PixelFxLibrary.FireballThrow, null, context);
                    casterRoot.transform.position = Vector3.up;
                    player.Tick(0.4f);
                    Check(handle.Duration == timeline.Duration, "Actor movement keeps the scheduled duration");
                    if (quality == PixelFxQuality.Off)
                    {
                        Check(!LayerRenderers(9).Any() && !LayerRenderers(11).Any() && casterRoot.transform.childCount == 1,
                            "Layered Off allocates no sprite surfaces");
                        player.Tick(handle.Duration);
                        Check(handle.IsDone && !handle.WasStopped, "Layered Off completes normally");
                        continue;
                    }

                    var back = LayerRenderers(9).Single();
                    var front = LayerRenderers(11).Single();
                    Check(back.transform.position == Vector3.up && front.transform.position == Vector3.up,
                        "Both Middle passes follow the caster");
                    Check(front.transform.rotation == Quaternion.identity && back.transform.rotation == Quaternion.identity,
                        "Facing left keeps the ring aligned with the view");
                    Check(AlphaSum(back.sprite.texture) > 0 && AlphaSum(front.sprite.texture) > 0
                        && !back.sprite.texture.GetRawTextureData().SequenceEqual(front.sprite.texture.GetRawTextureData()),
                        "Both Middle passes contain distinct visible pixels");

                    var launch = Vector3.up * 2;
                    casterRoot.transform.position = launch;
                    player.Tick(timeline.CastTime + timeline.FlightTime * 0.5f - 0.4f);
                    Check(!back.enabled && Vector3.Distance(front.transform.position, (launch + Target) * 0.5f) < 0.001f,
                        "Flight leaves the live caster position at release");
                    casterRoot.transform.position = Vector3.up * 3;
                    player.Tick(timeline.FlightTime * 0.25f);
                    Check(Vector3.Distance(front.transform.position, Vector3.Lerp(launch, Target, 0.75f)) < 0.001f,
                        "Flight no longer follows the caster");

                    targetObject.transform.position = Target + Vector3.down;
                    player.Tick(timeline.FlightTime * 0.25f + 0.12f);
                    var impact = LayerRenderers(21).Single();
                    var secondaryImpact = LayerRenderers(31).Single();
                    Check(impact.transform.position == targetObject.transform.position
                        && secondaryImpact.transform.position == secondaryObject.transform.position,
                        "Each Upper impact follows and sorts in front of its own target");
                    Check(AlphaSum(impact.sprite.texture) > AlphaSum(secondaryImpact.sprite.texture),
                        "Layered impacts preserve per-target strength");
                    targetObject.transform.position = Target + Vector3.down * 2;
                    player.Tick(0.02f);
                    Check(impact.transform.position == targetObject.transform.position, "Impact keeps following its target");
                    handle.Stop();
                    Check(back == null && front == null && secondaryImpact == null, "Stopping destroys both actor-relative passes");
                }
            }
            finally
            {
                Object.DestroyImmediate(casterRoot);
                Object.DestroyImmediate(targetObject);
                Object.DestroyImmediate(secondaryObject);
            }

            System.Collections.Generic.IEnumerable<SpriteRenderer> LayerRenderers(int order) =>
                casterRoot.scene.GetRootGameObjects()
                    .Where(root => root.name.StartsWith("PixelFX ", StringComparison.Ordinal))
                    .Select(root => root.GetComponent<SpriteRenderer>())
                    .Where(renderer => renderer != null && renderer.sortingOrder == order);
        }

        private static void ValidateActorMask()
        {
            var texture = new Texture2D(6, 3, TextureFormat.RGBA32, false);
            var obj = new GameObject("PixelFX actor mask validation", typeof(SpriteRenderer));
            Sprite first = null, second = null;
            try
            {
                var colors = new Color32[18];
                colors[0] = new Color32(42, 91, 130, 255);
                colors[7] = new Color32(131, 77, 13, 128);
                colors[17] = new Color32(7, 111, 184, 255);
                texture.SetPixels32(colors);
                texture.Apply();
                var pivot = new Vector2(0, 1);
                first = Sprite.Create(texture, new Rect(0, 0, 3, 3), pivot, 16, 0, SpriteMeshType.FullRect);
                second = Sprite.Create(texture, new Rect(3, 0, 3, 3), pivot, 16, 0, SpriteMeshType.FullRect);
                var actor = obj.GetComponent<SpriteRenderer>();
                var painter = new PixelPainter(16, 16, 8, 8);
                var buffer = new byte[16 * 16 * 4];
                var mask = new PixelFxActorMask();
                actor.sprite = first;
                Check(mask.Update(actor), "Actor mask captures current sprite");
                DrawMask(16);
                Check(Pixel(0, 2) == PixelPainter.Rgb(42, 91, 130) && Pixel(1, 1) == PixelPainter.Rgb(131, 77, 13),
                    "Actor mask preserves source RGB and tests nonzero source alpha");
                Check(Pixel(-1, 2) == PixelPainter.White && Pixel(0, 3) == PixelPainter.White && Pixel(-1, 3) == 0,
                    "Actor mask draws a four-neighbor outline outside the silhouette");

                actor.flipX = actor.flipY = true;
                Check(mask.Update(actor), "Actor mask reads live flips");
                DrawMask(16);
                Check(Pixel(-1, -3) == PixelPainter.Rgb(42, 91, 130) && Pixel(-2, -2) == PixelPainter.Rgb(131, 77, 13)
                    && Pixel(0, 2) == 0, "Actor mask flips around its own pivot");

                actor.flipX = actor.flipY = false;
                actor.sprite = second;
                Check(mask.Update(actor), "Actor mask captures a new frame from the same sheet");
                DrawMask(32);
                Check(Pixel(4, 0) == PixelPainter.Rgb(7, 111, 184) && Pixel(5, 1) == Pixel(4, 0)
                    && Pixel(3, 1) == PixelPainter.White && Pixel(1, 1) == 0,
                    "Actor mask scales from source to painter PPU and clears previous frame");

                texture.Apply(false, true);
                Check(!mask.Update(actor), "Actor mask reports an unreadable texture");
                DrawMask(16);
                Check(buffer.All(value => value == 0), "An unavailable mask never reuses stale pixels");
                actor.sprite = null;
                Check(!mask.Update(actor), "Actor mask handles a missing sprite");

                void DrawMask(double pixelsPerUnit)
                {
                    painter.Clear();
                    mask.DrawFill(painter, 0, 0, pixelsPerUnit, 0,
                        static (source, _) => PixelPainter.Rgb(source.r, source.g, source.b));
                    mask.DrawOutline(painter, 0, 0, pixelsPerUnit, PixelPainter.White);
                    painter.Composite(buffer, false, false);
                }

                uint Pixel(int x, int y)
                {
                    int offset = ((y + 8) * 16 + x + 8) * 4;
                    return buffer[offset + 3] == 0 ? 0 : PixelPainter.Rgb(buffer[offset], buffer[offset + 1], buffer[offset + 2]);
                }
            }
            finally
            {
                Object.DestroyImmediate(obj);
                Object.DestroyImmediate(first);
                Object.DestroyImmediate(second);
                Object.DestroyImmediate(texture);
            }
        }

        private static void ImportSample()
        {
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(PixelFxPlayer).Assembly);
            foreach (var sample in Sample.FindByPackage(package.name, package.version))
            {
                Check(sample.isImported || sample.Import(Sample.ImportOptions.None), "Samples import");
                Check(File.Exists(Path.Combine(sample.importPath, "PixelFxDemo.cs")), "Sample script imported");
                return;
            }
            throw new InvalidOperationException("No PixelFX sample registered.");
        }

        [MenuItem("Tools/PixelFX/Measure Quality (1, 10, 30)")]
        public static void Benchmark()
        {
            foreach (var quality in new[] { PixelFxQuality.Full, PixelFxQuality.Simplified })
            foreach (int count in new[] { 1, 10, 30 })
            {
                var surfaces = new PixelFxSurface[count];
                try
                {
                    for (int i = 0; i < count; i++)
                    {
                        var settings = PixelFxLibrary.Get(PixelFxLibrary.HeavyCleave).Defaults();
                        settings.seed += i;
                        var timeline = new PixelFxTimeline(PixelFxLibrary.HeavyCleave, settings, new PixelFxContext { Quality = quality });
                        surfaces[i] = new PixelFxSurface(timeline, false);
                        surfaces[i].Draw(PixelFxStage.Single, 0.5f, 1);
                    }
                    long raster = 0, upload = 0, allocated = 0;
                    for (int frame = 0; frame < 57; frame++)
                    {
                        foreach (var surface in surfaces)
                        {
                            long startBytes = GC.GetAllocatedBytesForCurrentThread();
                            long start = Stopwatch.GetTimestamp();
                            bool changed = surface.Render(PixelFxStage.Single, frame / 30f, 1);
                            long middle = Stopwatch.GetTimestamp();
                            if (changed) surface.Submit();
                            long end = Stopwatch.GetTimestamp();
                            if (frame == 0) continue;
                            raster += middle - start;
                            upload += end - middle;
                            allocated += GC.GetAllocatedBytesForCurrentThread() - startBytes;
                        }
                    }
                    double factor = 1000.0 / Stopwatch.Frequency / 56;
                    Debug.Log($"PixelFX {quality} x{count} | raster {raster * factor:F3} ms | submit {upload * factor:F3} ms | managed {allocated / 56.0:F0} B per sample");
                }
                finally { foreach (var surface in surfaces) surface?.Dispose(); }
            }
        }

        private static void Check(bool value, string test)
        {
            if (!value) throw new InvalidOperationException("PixelFX validation failed: " + test);
        }
    }
}
