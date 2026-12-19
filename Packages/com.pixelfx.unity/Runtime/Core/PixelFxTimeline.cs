using System;
using UnityEngine;

namespace PixelFx
{
    internal enum PixelFxStage { Single, Cast, Flight, Impact }
    internal enum HitFlashPart { Combined, Body, Accents }

    internal abstract class ProjectileTimeline
    {
        internal PixelFxHit[] Hits { get; private protected set; }
        internal float CastTime { get; private protected set; }
        internal float FlightTime { get; private protected set; }
        internal Vector3 CastOrigin { get; private protected set; }

        protected static PixelFxHit[] SnapshotHits(PixelFxContext context, Vector3 landing)
        {
            if (context.Hits == null) return new[] { new PixelFxHit(landing) };
            var hits = new PixelFxHit[context.Hits.Count];
            for (int i = 0; i < hits.Length; i++)
            {
                var hit = context.Hits[i];
                hits[i] = new PixelFxHit(hit.Binding.PositionOr(hit.Position), hit.Strength, hit.Binding);
            }
            return hits;
        }

        internal abstract bool Sample(int index, out PixelFxStage stage, ref float localTime,
            ref Vector3 position, out float rotation, out float strength);
    }

    internal sealed class PixelFxTimeline
    {
        internal readonly PixelFxSettings Settings;
        internal readonly PixelFxQuality Quality;
        internal readonly float Duration;
        internal readonly PixelFxDefinition Definition;
        internal readonly bool PreviewActor;
        internal readonly int HitSide;
        internal readonly PixelFxActorMask ActorMask;
        internal bool HasReplacement { get; set; }
        internal Matrix4x4 ActorToSurface { get; set; }
        internal readonly HitFlashPart FlashPart;
        private readonly Vector3 anchor;
        private readonly PixelFxActorBinding binding, castBinding;
        private readonly PixelFxActorBinding foregroundTarget;
        private bool ForegroundMove => Id == PixelFxLibrary.DashStrike || Id == PixelFxLibrary.PistolShots;
        private readonly Vector3 targetOffset;
        private readonly Vector3? separateCastOrigin;
        private readonly float angle;
        internal readonly ProjectileTimeline Projectile;

        internal string Id => Definition.Id;
        internal bool KeepUpright => Definition.KeepUpright || Id == PixelFxLibrary.HitFlash;
        internal PixelFxHit[] Hits => Projectile?.Hits ?? Array.Empty<PixelFxHit>();
        internal float CastTime => Projectile?.CastTime ?? 0;
        internal float FlightTime => Projectile?.FlightTime ?? 0;
        internal Vector3 PlacementOrigin => Projectile?.CastOrigin ?? separateCastOrigin ?? anchor;
        internal bool IsLayered(PixelFxStage stage) => Definition.LayeredStage == stage || separateCastOrigin.HasValue;

        internal PixelFxTimeline(string id, PixelFxSettings settings, PixelFxContext context, bool previewActor = false,
            HitFlashPart hitFlashPart = HitFlashPart.Combined)
        {
            var definition = PixelFxLibrary.Get(id);
            Definition = definition;
            Settings = settings?.Copy() ?? definition.Defaults();
            if (definition.IsOriginal && settings != null) Settings.ResolveParameters(definition.Parameters);
            var defaults = definition.Defaults();
            if (Settings.palette == null || Settings.palette.Length != defaults.palette.Length)
                Settings.palette = defaults.palette;
            if (defaults.sparkPalette != null && Settings.sparkPalette?.Length != defaults.sparkPalette.Length)
                Settings.sparkPalette = defaults.sparkPalette;
            if (defaults.impactPalette != null && Settings.impactPalette?.Length != defaults.impactPalette.Length)
                Settings.impactPalette = defaults.impactPalette;
            if (defaults.glowPalette != null && Settings.glowPalette?.Length != defaults.glowPalette.Length)
                Settings.glowPalette = defaults.glowPalette;
            if (defaults.cloudPalette != null && Settings.cloudPalette?.Length != defaults.cloudPalette.Length)
                Settings.cloudPalette = defaults.cloudPalette;
            if (defaults.rainPalette != null && Settings.rainPalette?.Length != defaults.rainPalette.Length)
                Settings.rainPalette = defaults.rainPalette;
            if (defaults.copperPalette != null && Settings.copperPalette?.Length != defaults.copperPalette.Length)
                Settings.copperPalette = defaults.copperPalette;
            if (defaults.steelPalette != null && Settings.steelPalette?.Length != defaults.steelPalette.Length)
                Settings.steelPalette = defaults.steelPalette;
            if (defaults.paintPalette != null && Settings.paintPalette?.Length != defaults.paintPalette.Length)
                Settings.paintPalette = defaults.paintPalette;
            if (defaults.stonePalette != null && Settings.stonePalette?.Length != defaults.stonePalette.Length)
                Settings.stonePalette = defaults.stonePalette;
            if (defaults.woodPalette != null && Settings.woodPalette?.Length != defaults.woodPalette.Length)
                Settings.woodPalette = defaults.woodPalette;
            Settings.scale = Limit(Settings.scale, 0.15f, 4, 1);
            if (id == PixelFxLibrary.Iris || id == PixelFxLibrary.StarIris)
            {
                Settings.focus.x = Limit(Settings.focus.x, 0, ScreenTransition.Width, defaults.focus.x);
                Settings.focus.y = Limit(Settings.focus.y, 0, ScreenTransition.Height, defaults.focus.y);
            }
            Settings.playbackSpeed = Limit(Settings.playbackSpeed, 0.1f, 4, 1);
            Settings.glow = Limit(Settings.glow, 0, 2, 1);
            Settings.bladeWidth = Limit(Settings.bladeWidth, 0.4f, 1.7f, 1);
            if (id == PixelFxLibrary.SpawnPortal)
                Settings.portalWidth = Limit(Settings.portalWidth, SpawnPortalEffect.MinWidth, SpawnPortalEffect.MaxWidth,
                    SpawnPortalEffect.DefaultWidth);
            if (id == PixelFxLibrary.WarpIn || id == PixelFxLibrary.RespawnBeam)
                Settings.warpWidth = Limit(Settings.warpWidth, WarpInEffect.MinWidth, WarpInEffect.MaxWidth, WarpInEffect.DefaultWidth);
            Settings.sparks = Limit(Settings.sparks, 0, 2, 1);
            Settings.flightSpeed = Limit(Settings.flightSpeed, 0.25f, 40, defaults.flightSpeed);
            Settings.blastSize = Limit(Settings.blastSize, 0.3f, 2, 1);
            Settings.spin = Limit(Settings.spin, 0, 16, 3.5f);
            Settings.trailRate = Mathf.Clamp(Settings.trailRate, 0, 180);
            if (id == PixelFxLibrary.CoinDrop)
                Settings.coinCount = Mathf.Clamp(Settings.coinCount, 1, CoinDropEffect.MaxCount);
            if (id == PixelFxLibrary.CoinCollect)
                Settings.collectCount = Mathf.Clamp(Settings.collectCount, 1, CoinCollectEffect.MaxCoins);
            if (id == PixelFxLibrary.Disintegrate)
                Settings.windStrength = Limit(Settings.windStrength, 0, DisintegrateEffect.MaxWind, 1);
            if (id == PixelFxLibrary.BulletTracer)
            {
                Settings.tracerLength = Limit(Settings.tracerLength, BulletTracerEffect.MinLength, BulletTracerEffect.MaxLength,
                    BulletTracerEffect.DefaultLength);
                Settings.tracerSpeed = Limit(Settings.tracerSpeed, BulletTracerEffect.MinSpeed, BulletTracerEffect.MaxSpeed,
                    BulletTracerEffect.DefaultSpeed);
            }
            else if (id == PixelFxLibrary.SmgBurst)
                Settings.height = Limit(Settings.height, SmgBurstEffect.MinHeight, SmgBurstEffect.MaxHeight,
                    SmgBurstEffect.DefaultHeight);
            else if (id == PixelFxLibrary.ShotgunBlast)
                Settings.height = Limit(Settings.height, ShotgunBlastEffect.MinHeight, ShotgunBlastEffect.MaxHeight,
                    ShotgunBlastEffect.DefaultHeight);
            else if (id == PixelFxLibrary.PistolShot)
                Settings.height = Limit(Settings.height, PistolShotEffect.MinHeight, PistolShotEffect.MaxHeight,
                    PistolShotEffect.DefaultHeight);
            else if (id == PixelFxLibrary.MagicMissile)
            {
                Settings.height = Limit(Settings.height, MagicMissileEffect.MinHeight, MagicMissileEffect.MaxHeight,
                    MagicMissileEffect.DefaultHeight);
                Settings.reach = Limit(Settings.reach, MagicMissileEffect.MinReach, MagicMissileEffect.MaxReach,
                    MagicMissileEffect.DefaultReach);
            }
            else if (id == PixelFxLibrary.Jetpack)
                Settings.jetLength = Mathf.Clamp(Settings.jetLength, JetpackEffect.MinLength, JetpackEffect.MaxLength);
            else if (id == PixelFxLibrary.ForceField)
                Settings.fieldRadius = Mathf.Clamp(Settings.fieldRadius, ForceFieldEffect.MinRadius, ForceFieldEffect.MaxRadius);
            else if (id == PixelFxLibrary.EmpBlast)
                Settings.empRadius = Limit(Settings.empRadius, EmpBlastEffect.MinRadius, EmpBlastEffect.MaxRadius, EmpBlastEffect.MaxRadius);
            else if (id == PixelFxLibrary.Rocket)
                Settings.rocketSpeed = Limit(Settings.rocketSpeed, RocketEffect.MinSpeed, RocketEffect.MaxSpeed,
                    RocketEffect.DefaultSpeed);
            else if (id == PixelFxLibrary.PlasmaShot)
            {
                Settings.plasmaSize = Limit(Settings.plasmaSize, PlasmaShotEffect.MinSize, PlasmaShotEffect.MaxSize,
                    PlasmaShotEffect.DefaultSize);
                Settings.plasmaSpeed = Limit(Settings.plasmaSpeed, PlasmaShotEffect.MinSpeed, PlasmaShotEffect.MaxSpeed,
                    PlasmaShotEffect.DefaultSpeed);
            }
            else if (id == PixelFxLibrary.LaserBolt)
                Settings.laserLength = Limit(Settings.laserLength, LaserBoltEffect.MinLength, LaserBoltEffect.MaxLength,
                    LaserBoltEffect.DefaultLength);
            else if (id == PixelFxLibrary.EnergyDisc)
            {
                Settings.discRadius = Limit(Settings.discRadius, EnergyDiscEffect.MinRadius, EnergyDiscEffect.MaxRadius,
                    EnergyDiscEffect.DefaultRadius);
                Settings.discTeeth = Mathf.Clamp(Settings.discTeeth, EnergyDiscEffect.MinTeeth, EnergyDiscEffect.MaxTeeth);
                Settings.discSpeed = Limit(Settings.discSpeed, EnergyDiscEffect.MinSpeed, EnergyDiscEffect.MaxSpeed,
                    EnergyDiscEffect.DefaultSpeed);
            }
            else if (id == PixelFxLibrary.ImpactFrame)
                Settings.lines = Mathf.Clamp(Settings.lines, 1, ImpactFrameEffect.MaxLines);
            else if (id == PixelFxLibrary.SpinSlash)
                Settings.radius = Limit(Settings.radius, SpinSlashEffect.MinRadius, SpinSlashEffect.MaxRadius, SpinSlashEffect.DefaultRadius);
            else if (id == PixelFxLibrary.SwordSlash || id == PixelFxLibrary.DashStrike || id == PixelFxLibrary.SwordCombo)
                Settings.radius = Limit(Settings.radius, SwordSlashEffect.MinRadius, SwordSlashEffect.MaxRadius, SwordSlashEffect.DefaultRadius);
            else if (id == PixelFxLibrary.SignalFlare)
                Settings.height = Limit(Settings.height, SignalFlareEffect.MinHeight, SignalFlareEffect.MaxHeight, SignalFlareEffect.DefaultHeight);
            else if (id == PixelFxLibrary.CannonShot)
                Settings.height = Limit(Settings.height, CannonShotEffect.MinHeight, CannonShotEffect.MaxHeight, CannonShotEffect.DefaultHeight);
            else if (id == PixelFxLibrary.BulletImpact)
                Settings.height = Limit(Settings.height, BulletImpactEffect.MinHeight, BulletImpactEffect.MaxHeight, BulletImpactEffect.DefaultHeight);
            else if (id == PixelFxLibrary.Thrust)
                Settings.reach = Limit(Settings.reach, ThrustEffect.MinReach, ThrustEffect.MaxReach, ThrustEffect.DefaultReach);
            else if (id == PixelFxLibrary.Thunderclap)
                Settings.reach = Limit(Settings.reach, ThunderclapEffect.MinReach, ThunderclapEffect.MaxReach, ThunderclapEffect.DefaultReach);
            else if (id == PixelFxLibrary.FrostNova)
                Settings.reach = Limit(Settings.reach, FrostNovaEffect.MinReach, FrostNovaEffect.MaxReach, FrostNovaEffect.DefaultReach);
            else if (id == PixelFxLibrary.SnowflakeBurst)
                Settings.flakeCount = Mathf.Clamp(Settings.flakeCount, 1, SnowflakeBurstEffect.MaxCount);
            else if (id == PixelFxLibrary.PlasmaBall)
                Settings.tendrils = Mathf.Clamp(Settings.tendrils, 1, PlasmaBallEffect.MaxTendrils);
            else if (id == PixelFxLibrary.FrostBreath)
            {
                Settings.frostSpread = Limit(Settings.frostSpread, FrostBreathEffect.MinSpread, FrostBreathEffect.MaxSpread, FrostBreathEffect.DefaultSpread);
                Settings.frostPower = Limit(Settings.frostPower, FrostBreathEffect.MinPower, FrostBreathEffect.MaxPower, FrostBreathEffect.DefaultPower);
            }
            else if (id == PixelFxLibrary.IceLance)
                Settings.lanceLength = Limit(Settings.lanceLength, IceLanceEffect.MinLength, IceLanceEffect.MaxLength, IceLanceEffect.DefaultLength);
            else if (id == PixelFxLibrary.WhipCrack)
                Settings.whipLength = Limit(Settings.whipLength, WhipCrackEffect.MinLength, WhipCrackEffect.MaxLength, WhipCrackEffect.DefaultLength);
            else if (id == PixelFxLibrary.BlizzardVortex)
                Settings.height = Limit(Settings.height, BlizzardVortexEffect.MinHeight, BlizzardVortexEffect.MaxHeight, BlizzardVortexEffect.DefaultHeight);
            else if (id == PixelFxLibrary.Geyser)
                Settings.height = Limit(Settings.height, GeyserEffect.MinHeight, GeyserEffect.MaxHeight, GeyserEffect.DefaultHeight);
            else if (id == PixelFxLibrary.WaterJet)
                Settings.waterJetLength = Limit(Settings.waterJetLength, WaterJetEffect.MinLength,
                    WaterJetEffect.MaxLength, WaterJetEffect.DefaultLength);
            else if (id == PixelFxLibrary.WaterOrb)
                Settings.waterOrbRadius = Limit(Settings.waterOrbRadius, WaterOrbEffect.MinRadius, WaterOrbEffect.MaxRadius, WaterOrbEffect.DefaultRadius);
            else if (id == PixelFxLibrary.Portal)
            {
                Settings.arcanePortalWidth = Limit(Settings.arcanePortalWidth, PortalEffect.MinWidth, PortalEffect.MaxWidth,
                    PortalEffect.DefaultWidth);
                Settings.arcanePortalHeight = Limit(Settings.arcanePortalHeight, PortalEffect.MinHeight, PortalEffect.MaxHeight,
                    PortalEffect.DefaultHeight);
            }
            else if (id == PixelFxLibrary.Eyeball)
                Settings.eyeballHover = Limit(Settings.eyeballHover, EyeballEffect.MinHover, EyeballEffect.MaxHover,
                    EyeballEffect.DefaultHover);
            else if (id == PixelFxLibrary.FlyingSkull)
                Settings.skullHover = Limit(Settings.skullHover, FlyingSkullEffect.MinHover, FlyingSkullEffect.MaxHover,
                    FlyingSkullEffect.DefaultHover);
            else if (id == PixelFxLibrary.Ghost)
                Settings.ghostHover = Limit(Settings.ghostHover, GhostEffect.MinHover, GhostEffect.MaxHover,
                    GhostEffect.DefaultHover);
            else if (id == PixelFxLibrary.Slime)
                Settings.slimeHop = Limit(Settings.slimeHop, SlimeEffect.MinHop, SlimeEffect.MaxHop,
                    SlimeEffect.DefaultHop);
            else if (id == PixelFxLibrary.Wisp)
                Settings.wispHover = Limit(Settings.wispHover, WispEffect.MinHover, WispEffect.MaxHover,
                    WispEffect.DefaultHover);
            else if (id == PixelFxLibrary.Boulder)
                Settings.boulderRadius = Limit(Settings.boulderRadius, BoulderEffect.MinRadius, BoulderEffect.MaxRadius,
                    BoulderEffect.DefaultRadius);
            else if (id == PixelFxLibrary.PoisonCloud)
                Settings.poisonSpread = Limit(Settings.poisonSpread, PoisonCloudEffect.MinSpread, PoisonCloudEffect.MaxSpread,
                    PoisonCloudEffect.DefaultSpread);
            else if (id == PixelFxLibrary.Quake)
                Settings.reach = Limit(Settings.reach, QuakeEffect.MinReach, QuakeEffect.MaxReach,
                    QuakeEffect.DefaultReach);
            else if (id == PixelFxLibrary.Thorns)
                Settings.thornCount = Mathf.Clamp(Settings.thornCount, ThornsEffect.MinCount, ThornsEffect.MaxCount);
            else if (id == PixelFxLibrary.ChestOpen)
                Settings.chestCoins = Mathf.Clamp(Settings.chestCoins, ChestOpenEffect.MinCount, ChestOpenEffect.MaxCount);
            else if (id == PixelFxLibrary.Tornado)
                Settings.height = Limit(Settings.height, TornadoEffect.MinHeight, TornadoEffect.MaxHeight,
                    TornadoEffect.DefaultHeight);
            else if (id == PixelFxLibrary.ToxicPuddle)
                Settings.puddleHalfWidth = Limit(Settings.puddleHalfWidth, ToxicPuddleEffect.MinHalfWidth, ToxicPuddleEffect.MaxHalfWidth,
                    ToxicPuddleEffect.DefaultHalfWidth);
            else if (id == PixelFxLibrary.Rain)
                Settings.rainDensity = Limit(Settings.rainDensity, 0, RainEffect.MaxDensity, RainEffect.DefaultDensity);
            else if (id == PixelFxLibrary.Waterfall)
            {
                Settings.waterfallHeight = Mathf.Clamp(Settings.waterfallHeight, WaterfallEffect.MinHeight, WaterfallEffect.MaxHeight);
                Settings.waterfallHalfWidth = Mathf.Clamp(Settings.waterfallHalfWidth, WaterfallEffect.MinHalfWidth, WaterfallEffect.MaxHalfWidth);
            }
            else if (id == PixelFxLibrary.Drip)
                Settings.height = Limit(Settings.height, DripEffect.MinHeight, DripEffect.MaxHeight, DripEffect.DefaultHeight);
            else if (id == PixelFxLibrary.SoulRise)
                Settings.height = Limit(Settings.height, SoulRiseEffect.MinHeight, SoulRiseEffect.MaxHeight, SoulRiseEffect.DefaultHeight);
            else if (id == PixelFxLibrary.IceCrystal)
                Settings.height = Limit(Settings.height, IceCrystalEffect.MinHeight, IceCrystalEffect.MaxHeight, IceCrystalEffect.DefaultHeight);
            else if (id == PixelFxLibrary.EarthStomp || id == PixelFxLibrary.EarthSpike)
                Settings.height = Limit(Settings.height, EarthStompEffect.MinHeight, EarthStompEffect.MaxHeight, EarthStompEffect.DefaultHeight);
            else if (id == PixelFxLibrary.IceSpikes)
            {
                Settings.reach = Limit(Settings.reach, IceSpikesEffect.MinReach, IceSpikesEffect.MaxReach, IceSpikesEffect.DefaultReach);
                Settings.height = Limit(Settings.height, IceSpikesEffect.MinHeight, IceSpikesEffect.MaxHeight, IceSpikesEffect.DefaultHeight);
            }
            context ??= new PixelFxContext();
            Quality = context.Quality ?? PixelFxPlayer.DefaultQuality;
            binding = context.Binding;
            if (id == PixelFxLibrary.GroundPound && binding.SortingRenderer == null && binding.Anchor == null)
                binding = context.CastBinding;
            if (ForegroundMove || id == PixelFxLibrary.SwordCombo)
            {
                if (binding.SortingRenderer == null && binding.Anchor == null) binding = context.CastBinding;
                if (context.Hits?.Count > 0) foregroundTarget = context.Hits[0].Binding;
            }
            PreviewActor = previewActor;
            FlashPart = hitFlashPart;
            if (binding.Actor != null && Quality != PixelFxQuality.Off
                && (definition.UsesProjectedActorMask
                    || (id == PixelFxLibrary.HitFlash && hitFlashPart != HitFlashPart.Accents)))
                ActorMask = new PixelFxActorMask();
            castBinding = context.CastBinding;
            anchor = binding.PositionOr(context.Position, definition.DefaultActorAnchor);
            Vector2 direction = context.Direction.sqrMagnitude > 0 ? context.Direction.normalized : Vector2.right;
            HitSide = direction.x < 0 ? -1 : 1;
            angle = KeepUpright ? 0 : Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            if (definition.TargetFootX != 0)
            {
                targetOffset = Vector3.right * (HitSide * definition.TargetFootX * Settings.scale / 32);
                // A bound target supplies the foot point. Without it, Position is the caster's foot.
                if (context.Hits?.Count > 0 && (context.Hits[0].Binding.SortingRenderer != null || context.Hits[0].Binding.Anchor != null))
                    binding = context.Hits[0].Binding;
                var caster = castBinding.PositionOr(context.Position, PixelFxLayer.Lower);
                anchor = binding.PositionOr(context.LandingPoint ?? (caster + targetOffset), PixelFxLayer.Lower);
                // Keep the authored frame intact unless the cues need independent positions or sorting.
                if (id == PixelFxLibrary.MeteorCall && (castBinding.SortingRenderer != null || castBinding.Anchor != null
                    || binding.SortingRenderer != null || binding.Anchor != null || anchor != caster + targetOffset))
                    separateCastOrigin = caster;
            }
            if (id == PixelFxLibrary.IceLanceThrow)
            {
                Settings.lanceLength = Limit(Settings.lanceLength, IceLanceEffect.MinLength, IceLanceEffect.MaxLength, IceLanceEffect.DefaultLength);
                Settings.flakeCount = Mathf.Clamp(Settings.flakeCount, 1, SnowflakeBurstEffect.MaxCount);
                if (castBinding.SortingRenderer == null && castBinding.Anchor == null) castBinding = binding;
                Projectile = new IceLanceThrowTimeline(context, Settings, direction, angle, castBinding);
            }
            else if (id == PixelFxLibrary.ArrowShot)
            {
                if (castBinding.SortingRenderer == null && castBinding.Anchor == null) castBinding = binding;
                Projectile = new ArrowShotTimeline(context, Settings, direction, angle, castBinding);
            }
            else if (id == PixelFxLibrary.FireballThrow)
                Projectile = new FireballThrowTimeline(context, Settings, direction, angle);
            if (Projectile != null)
            {
                Duration = (CastTime + FlightTime + definition.Duration) / Settings.playbackSpeed;
            }
            else if (id == PixelFxLibrary.ChargeUp)
            {
                Settings.castDuration = Limit(Settings.castDuration, ChargeUpEffect.MinCharge,
                    ChargeUpEffect.MaxCharge, ChargeUpEffect.DefaultCharge);
                Duration = (Settings.castDuration + ChargeUpEffect.ReleaseDuration) / Settings.playbackSpeed;
            }
            else
            {
                Duration = definition.Duration / Settings.playbackSpeed;
            }
        }

        internal int SurfaceCount => Quality == PixelFxQuality.Off ? 0 :
            separateCastOrigin.HasValue ? 2 : Projectile == null ? 1 : Mathf.Max(1, Projectile.Hits.Length);

        internal bool Sample(float seconds, int index, out PixelFxStage stage, out float localTime,
            out Vector3 position, out float angle, out float strength)
        {
            localTime = seconds * Settings.playbackSpeed;
            position = anchor - targetOffset;
            angle = this.angle;
            strength = 1;
            stage = PixelFxStage.Single;
            if (index >= SurfaceCount || seconds < 0 || seconds >= Duration) return false;
            if (separateCastOrigin is Vector3 caster)
            {
                // The circle may follow the caster. The meteor stays over the original ground point.
                if (index == 0)
                {
                    stage = PixelFxStage.Cast;
                    position = castBinding.Follow ? castBinding.PositionOr(caster, PixelFxLayer.Lower) : caster;
                    return localTime < MagicCircleCastEffect.Duration;
                }
                stage = PixelFxStage.Impact;
                return localTime >= MeteorCallEffect.DropTime;
            }
            if (binding.Follow && !ForegroundMove && Id != PixelFxLibrary.HomingMissile
                && Id != PixelFxLibrary.RocketLauncher && Id != PixelFxLibrary.SwordCombo)
                position = binding.PositionOr(anchor, Definition.DefaultActorAnchor) - targetOffset;
            return Projectile == null || Projectile.Sample(index, out stage, ref localTime, ref position, out angle, out strength);
        }

        // One front texture spans both actors. The back texture sorts just behind the bound target.
        internal Renderer FrontRenderer(PixelFxActorBinding layer)
        {
            if (layer.Layer != PixelFxLayer.Lower)
            {
                if (Id == PixelFxLibrary.RocketLauncher) return PixelFxActorBinding.Foreground(castBinding, binding).SortingRenderer;
                if (Id == PixelFxLibrary.SwordCombo) return PixelFxActorBinding.Foreground(binding, foregroundTarget).SortingRenderer;
            }
            return layer.SortingRenderer;
        }

        internal PixelFxActorBinding BindingFor(PixelFxStage stage, int index)
        {
            switch (stage)
            {
                case PixelFxStage.Single when Id == PixelFxLibrary.RocketLauncher && binding.SortingRenderer == null:
                    return PixelFxActorBinding.Foreground(castBinding, default);
                case PixelFxStage.Single when Id == PixelFxLibrary.SwordCombo:
                    return foregroundTarget.SortingRenderer != null ? foregroundTarget : binding;
                case PixelFxStage.Single when ForegroundMove:
                    return PixelFxActorBinding.Foreground(binding, foregroundTarget);
                case PixelFxStage.Single: return binding;
                case PixelFxStage.Flight when Id == PixelFxLibrary.ArrowShot || Id == PixelFxLibrary.IceLanceThrow:
                case PixelFxStage.Cast: return castBinding;
                case PixelFxStage.Impact when separateCastOrigin.HasValue: return binding;
                case PixelFxStage.Impact: return Hits[index].Binding;
                default: return default;
            }
        }

        internal static float Limit(float value, float min, float max, float fallback) =>
            float.IsNaN(value) || float.IsInfinity(value) ? fallback : Mathf.Clamp(value, min, max);
    }
}
