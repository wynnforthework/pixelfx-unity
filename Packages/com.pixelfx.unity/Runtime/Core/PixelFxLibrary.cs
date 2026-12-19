using System;
using System.Collections.Generic;
using UnityEngine;

namespace PixelFx
{
    public sealed class PixelFxDefinition
    {
        public string Id { get; }
        public string Name { get; }
        public string Category { get; }
        public bool IsOriginal => CustomType != null;
        internal Type CustomType { get; set; }
        internal PixelFxParameter[] Parameters { get; set; } = Array.Empty<PixelFxParameter>();
        internal float ThumbnailTime { get; }
        internal float Duration { get; }
        internal (int Width, int Height, int OriginX, int OriginY) Canvas { get; }
        internal Func<PixelFxTimeline, PixelFxFrameRenderer> CreateRenderer { get; }
        internal Func<PixelFxTimeline, PixelFxLayerRenderer> CreateLayerRenderer { get; set; }
        internal PixelFxStage? LayeredStage { get; set; }
        internal PixelFxLayer? DefaultActorAnchor { get; set; }
        // Target foot position in pixels from the caster's pivot.
        internal int TargetFootX { get; set; }
        internal bool UsesProjectedActorMask { get; set; }
        internal ActorReplacementMode ActorReplacement { get; set; }
        internal bool UsesBackActorMask { get; set; }
        internal bool KeepUpright { get; set; }
        private readonly int seed;
        private readonly uint[] palette;

        internal PixelFxDefinition(string id, string name, string category, int seed, float thumbnailTime, float duration,
            (int Width, int Height, int OriginX, int OriginY) canvas,
            Func<PixelFxTimeline, PixelFxFrameRenderer> createRenderer, params uint[] palette)
        {
            Id = id;
            Name = name;
            Category = category;
            this.seed = seed;
            ThumbnailTime = thumbnailTime;
            Duration = duration;
            Canvas = canvas;
            CreateRenderer = createRenderer;
            this.palette = palette;
        }

        public PixelFxSettings Defaults()
        {
            var result = new PixelFxSettings { seed = seed, palette = new Color[palette.Length] };
            if (Id == PixelFxLibrary.IceSpikes) result.reach = IceSpikesEffect.DefaultReach;
            if (Id == PixelFxLibrary.Quake) result.reach = QuakeEffect.DefaultReach;
            if (Id == PixelFxLibrary.StarIris) result.focus = new Vector2(160, 96);
            if (Id == PixelFxLibrary.Thunderclap) result.reach = ThunderclapEffect.DefaultReach;
            if (Id == PixelFxLibrary.ShieldBlock) result.sparkPalette = ShieldBlockEffect.DefaultSparkPalette();
            if (Id == PixelFxLibrary.ClawSwipe) result.sparkPalette = ClawSwipeEffect.DefaultSparkPalette();
            if (Id == PixelFxLibrary.DaggerFlurry) result.sparkPalette = DaggerFlurryEffect.DefaultSparkPalette();
            if (Id == PixelFxLibrary.SwordSlash) result.radius = SwordSlashEffect.DefaultRadius;
            if (Id == PixelFxLibrary.EarthStomp || Id == PixelFxLibrary.EarthSpike)
            {
                result.height = EarthStompEffect.DefaultHeight;
                result.glowPalette = new Color[]
                {
                    new Color32(0x4a, 0x1a, 0x0c, 255), new Color32(0xa8, 0x40, 0x1a, 255),
                    new Color32(0xff, 0x8a, 0x2a, 255), new Color32(0xff, 0xd2, 0x7a, 255), new Color32(0xff, 0xf4, 0xd0, 255),
                };
            }
            if (Id == PixelFxLibrary.DashStrike)
            {
                result.radius = SwordSlashEffect.DefaultRadius;
                result.sparkPalette = DoubleSlashEffect.DefaultSparkPalette();
                result.impactPalette = PixelFxLibrary.Get(PixelFxLibrary.CriticalHit).Defaults().palette;
            }
            if (Id == PixelFxLibrary.SwordCombo)
            {
                result.radius = SwordSlashEffect.DefaultRadius;
                result.sparkPalette = DoubleSlashEffect.DefaultSparkPalette();
                result.glowPalette = PixelFxLibrary.Get(PixelFxLibrary.DoubleSlash).Defaults().palette;
                result.impactPalette = PixelFxLibrary.Get(PixelFxLibrary.HeavyCleave).Defaults().palette;
            }
            if (Id == PixelFxLibrary.ForceField) result.sparkPalette = ForceFieldEffect.SparkPalette();
            if (Id == PixelFxLibrary.EnergyCore || Id == PixelFxLibrary.Jetpack ||
                Id == PixelFxLibrary.LaserGrid || Id == PixelFxLibrary.TeleporterPad)
                result.steelPalette = EnergyCoreEffect.MetalPalette();
            if (Id == PixelFxLibrary.BlackHole) result.stonePalette = BlackHoleEffect.StonePalette();
            if (Id == PixelFxLibrary.Curse) result.stonePalette = CurseEffect.BonePalette();
            if (Id == PixelFxLibrary.NecroSkulls) result.stonePalette = NecroSkullsEffect.BonePalette();
            if (Id == PixelFxLibrary.Eclipse) result.glowPalette = EclipseEffect.PearlPalette();
            if (Id == PixelFxLibrary.SoulDrain) result.glowPalette = SoulDrainEffect.SoulPalette();
            if (Id == PixelFxLibrary.Poof)
                result.sparkPalette = new Color[]
                {
                    new Color32(0xff, 0xd8, 0x4a, 255), new Color32(0xff, 0xf3, 0xa6, 255), Color.white
                };
            if (Id == PixelFxLibrary.EggHatch)
                result.glowPalette = new Color[]
                {
                    new Color32(0xff, 0x8a, 0x2a, 255), new Color32(0xff, 0xd2, 0x5a, 255),
                    new Color32(0xff, 0xf3, 0xc0, 255)
                };
            if (Id == PixelFxLibrary.DissolveBurn)
                result.stonePalette = new Color[]
                {
                    new Color32(0x2a, 0x24, 0x28, 255), new Color32(0x4a, 0x42, 0x48, 255),
                    new Color32(0x6e, 0x66, 0x70, 255)
                };
            if (Id == PixelFxLibrary.Disintegrate)
                result.glowPalette = new Color[]
                {
                    new Color32(0x7a, 0x3a, 0xe4, 255), new Color32(0xb6, 0x82, 0xff, 255),
                    new Color32(0xec, 0xd2, 0xff, 255)
                };
            if (Id == PixelFxLibrary.CoinDrop)
                result.cloudPalette = new Color[]
                {
                    new Color32(0x3a, 0x34, 0x50, 255), new Color32(0x6c, 0x66, 0x88, 255),
                    new Color32(0xa8, 0xa2, 0xc0, 255), new Color32(0xdc, 0xd8, 0xea, 255),
                };
            if (Id == PixelFxLibrary.TractorBeam)
            {
                result.steelPalette = TractorBeamEffect.HullPalette();
                result.stonePalette = TractorBeamEffect.StonePalette();
            }
            if (Id == PixelFxLibrary.Hologram)
            {
                result.steelPalette = EnergyCoreEffect.MetalPalette();
                result.sparkPalette = new Color[] { new Color32(0xff, 0x4f, 0xd8, 255) };
            }
            if (Id == PixelFxLibrary.Rocket)
            {
                result.steelPalette = RocketEffect.MetalPalette();
                result.paintPalette = RocketEffect.PaintPalette();
                result.cloudPalette = RocketEffect.SmokePalette();
            }
            if (Id == PixelFxLibrary.RocketLauncher)
                result.impactPalette = PixelFxLibrary.Get(PixelFxLibrary.SmallExplosion).Defaults().palette;
            if (Id == PixelFxLibrary.HomingMissile)
            {
                result.stone = new Color32(0x4a, 0x3f, 0x69, 255);
                result.steelPalette = new Color[]
                {
                    new Color32(0x25, 0x24, 0x3a, 255), new Color32(0x3e, 0x40, 0x58, 255),
                    new Color32(0x61, 0x66, 0x7f, 255), new Color32(0x8e, 0x97, 0xb0, 255),
                    new Color32(0xc4, 0xcc, 0xe0, 255),
                };
                result.cloudPalette = new Color[]
                {
                    new Color32(0x26, 0x22, 0x2e, 255), new Color32(0x3b, 0x36, 0x44, 255),
                    new Color32(0x54, 0x4e, 0x5e, 255), new Color32(0x6f, 0x69, 0x79, 255),
                    new Color32(0x8c, 0x85, 0x96, 255), new Color32(0xac, 0xa5, 0xb5, 255),
                    new Color32(0xcb, 0xc4, 0xd2, 255),
                };
            }
            if (Id == PixelFxLibrary.ShotgunBlast)
            {
                result.height = ShotgunBlastEffect.DefaultHeight;
                result.cloudPalette = ShotgunBlastEffect.SmokePalette();
                result.copperPalette = ShotgunBlastEffect.ShellPalette();
            }
            if (Id == PixelFxLibrary.PistolShot || Id == PixelFxLibrary.SmgBurst)
            {
                result.height = Id == PixelFxLibrary.SmgBurst ? SmgBurstEffect.DefaultHeight : PistolShotEffect.DefaultHeight;
                result.cloudPalette = ProjectileMuzzle.SmokePalette();
                result.copperPalette = ProjectileMuzzle.BrassPalette();
            }
            if (Id == PixelFxLibrary.MagicMissile)
            {
                result.height = MagicMissileEffect.DefaultHeight;
                result.reach = MagicMissileEffect.DefaultReach;
            }
            if (Id == PixelFxLibrary.SignalFlare)
            {
                result.height = SignalFlareEffect.DefaultHeight;
                result.cloudPalette = new Color[]
                {
                    new Color32(0x1e, 0x1a, 0x26, 255), new Color32(0x2e, 0x29, 0x38, 255),
                    new Color32(0x43, 0x3d, 0x4d, 255), new Color32(0x5b, 0x54, 0x66, 255),
                    new Color32(0x77, 0x70, 0x7f, 255), new Color32(0x95, 0x8e, 0x9c, 255),
                    new Color32(0xb3, 0xac, 0xb9, 255),
                };
            }
            if (Id == PixelFxLibrary.CannonShot)
            {
                result.height = CannonShotEffect.DefaultHeight;
                result.cloudPalette = new Color[]
                {
                    new Color32(0x3a, 0x35, 0x42, 255), new Color32(0x55, 0x50, 0x5e, 255),
                    new Color32(0x73, 0x6d, 0x7c, 255), new Color32(0x93, 0x8d, 0x9b, 255),
                    new Color32(0xb3, 0xad, 0xba, 255), new Color32(0xd2, 0xcd, 0xd6, 255),
                    new Color32(0xec, 0xe8, 0xee, 255),
                };
                result.steelPalette = new Color[]
                {
                    new Color32(0x14, 0x12, 0x18, 255), new Color32(0x2c, 0x2a, 0x34, 255),
                    new Color32(0x4c, 0x4a, 0x58, 255), new Color32(0x8a, 0x88, 0x98, 255),
                };
            }
            if (Id == PixelFxLibrary.BulletTracer)
                result.cloudPalette = BulletTracerEffect.SmokePalette();
            if (Id == PixelFxLibrary.PistolShots)
                result.impactPalette = PixelFxLibrary.Get(PixelFxLibrary.HitSpark).Defaults().palette;
            if (Id == PixelFxLibrary.MeteorCall)
                result.impactPalette = PixelFxLibrary.Get(PixelFxLibrary.Meteor).Defaults().palette;
            if (Id == PixelFxLibrary.Thrust) result.reach = ThrustEffect.DefaultReach;
            if (Id == PixelFxLibrary.DoubleSlash || Id == PixelFxLibrary.SpearSweep ||
                Id == PixelFxLibrary.SpinSlash || Id == PixelFxLibrary.SwordSlash ||
                Id == PixelFxLibrary.Thrust || Id == PixelFxLibrary.Uppercut || Id == PixelFxLibrary.WhipCrack)
                result.sparkPalette = DoubleSlashEffect.DefaultSparkPalette();
            if (Id == PixelFxLibrary.IceLanceThrow)
            {
                result.castDuration = IceLanceThrowTimeline.ThrowTime;
                result.flightSpeed = IceLanceThrowTimeline.Speed;
                result.glowPalette = new Color[]
                {
                    new Color32(0x0c, 0x14, 0x30, 255), new Color32(0x16, 0x2c, 0x5c, 255),
                    new Color32(0x1f, 0x4f, 0x94, 255), new Color32(0x2f, 0x7f, 0xcc, 255),
                    new Color32(0x58, 0xb4, 0xec, 255), new Color32(0x9b, 0xdc, 0xff, 255),
                    new Color32(0xd8, 0xf4, 0xff, 255), Color.white,
                };
            }
            if (Id == PixelFxLibrary.Arrow || Id == PixelFxLibrary.ArrowShot)
            {
                result.woodPalette = new Color[]
                {
                    new Color32(0x3a, 0x24, 0x14, 255), new Color32(0x6e, 0x44, 0x22, 255),
                    new Color32(0xa8, 0x72, 0x3c, 255), new Color32(0xd8, 0xa8, 0x68, 255),
                };
                result.steelPalette = new Color[]
                {
                    new Color32(0x2e, 0x36, 0x48, 255), new Color32(0x5a, 0x66, 0x80, 255),
                    new Color32(0x9a, 0xa6, 0xba, 255), new Color32(0xdf, 0xe7, 0xf2, 255),
                };
            }
            if (Id == PixelFxLibrary.ArrowShot)
            {
                result.castDuration = ArrowShotTimeline.DrawTime;
                result.flightSpeed = ArrowShotTimeline.Speed;
                result.sparkPalette = PixelFxLibrary.Get(PixelFxLibrary.HitSpark).Defaults().palette;
            }
            if (Id == PixelFxLibrary.ChargeUp) result.castDuration = ChargeUpEffect.DefaultCharge;
            if (Id == PixelFxLibrary.BallLightning || Id == PixelFxLibrary.ChainLightning ||
                Id == PixelFxLibrary.ChargeUp || Id == PixelFxLibrary.Electrified || Id == PixelFxLibrary.LightningStrike ||
                Id == PixelFxLibrary.SparkArc || Id == PixelFxLibrary.StormCloud || Id == PixelFxLibrary.TeslaCoil ||
                Id == PixelFxLibrary.Thunderclap || Id == PixelFxLibrary.LightningCall)
                result.sparkPalette = LightningBolt.DefaultSparkPalette();
            if (Id == PixelFxLibrary.TeslaCoil)
            {
                result.copperPalette = TeslaCoilEffect.DefaultCopperPalette();
                result.steelPalette = TeslaCoilEffect.DefaultSteelPalette();
            }
            if (Id == PixelFxLibrary.StormCloud)
            {
                result.cloudPalette = StormCloudEffect.DefaultCloudPalette();
                result.rainPalette = StormCloudEffect.DefaultRainPalette();
            }
            if (Id == PixelFxLibrary.HeavyLanding || Id == PixelFxLibrary.HammerSmash || Id == PixelFxLibrary.SpearSweep)
                result.stone = new Color32(0x4a, 0x3f, 0x69, 255);
            if (Id == PixelFxLibrary.BulletImpact) result.height = BulletImpactEffect.DefaultHeight;
            if (Id == PixelFxLibrary.IceCrystal) result.height = IceCrystalEffect.DefaultHeight;
            if (Id == PixelFxLibrary.SoulRise) result.height = SoulRiseEffect.DefaultHeight;
            if (Id == PixelFxLibrary.BlizzardVortex) result.height = BlizzardVortexEffect.DefaultHeight;
            if (Id == PixelFxLibrary.CartoonPow) result.text = CartoonPowEffect.DefaultText;
            if (Id == PixelFxLibrary.ComboCounter) result.label = "COMBO";
            if (Id == PixelFxLibrary.Drip) result.height = DripEffect.DefaultHeight;
            if (Id == PixelFxLibrary.Geyser) result.height = GeyserEffect.DefaultHeight;
            if (Id == PixelFxLibrary.Tornado) result.height = TornadoEffect.DefaultHeight;
            if (Id == PixelFxLibrary.QuestComplete) result.text = "QUEST COMPLETE";
            if (Id == PixelFxLibrary.LevelUp) result.text = "LEVEL UP!";
            if (Id == PixelFxLibrary.DamageNumber) result.text = "-27";
            if (Id == PixelFxLibrary.CritNumber) { result.text = "128!"; result.label = "CRIT"; }
            if (Id == PixelFxLibrary.Countdown) result.text = "GO!";
            if (Id == PixelFxLibrary.Achievement)
            {
                result.title = "ACHIEVEMENT";
                result.text = "UNLOCKED";
            }
            for (int i = 0; i < palette.Length; i++)
                result.palette[i] = new Color32((byte)(palette[i] >> 16), (byte)(palette[i] >> 8), (byte)palette[i], 255);
            if (IsOriginal) result.ResolveParameters(Parameters);
            return result;
        }
    }

    public static class PixelFxLibrary
    {
        public const string HeavyCleave = "melee/heavy-cleave";
        public const string ClawSwipe = "melee/claw-swipe";
        public const string DaggerFlurry = "melee/dagger-flurry";
        public const string DoubleSlash = "melee/double-slash";
        public const string HammerSmash = "melee/hammer-smash";
        public const string ScytheReap = "melee/scythe-reap";
        public const string SpearSweep = "melee/spear-sweep";
        public const string SpinSlash = "melee/spin-slash";
        public const string SwordSlash = "melee/sword-slash";
        public const string Thrust = "melee/thrust";
        public const string Uppercut = "melee/uppercut";
        public const string WhipCrack = "melee/whip-crack";
        public const string Arrow = "projectiles/arrow";
        public const string BulletTracer = "projectiles/bullet-tracer";
        public const string CannonShot = "projectiles/cannonball";
        public const string EnergyDisc = "projectiles/energy-disc";
        public const string SignalFlare = "projectiles/flare";
        public const string HomingMissile = "projectiles/homing-missile";
        public const string LaserBolt = "projectiles/laser-bolt";
        public const string MagicMissile = "projectiles/magic-missile";
        public const string PistolShot = "projectiles/muzzle-pistol";
        public const string ShotgunBlast = "projectiles/muzzle-shotgun";
        public const string SmgBurst = "projectiles/muzzle-smg";
        public const string PlasmaShot = "projectiles/plasma-shot";
        public const string Rocket = "projectiles/rocket";
        public const string EmpBlast = "scifi/emp-blast";
        public const string EnergyCore = "scifi/energy-core";
        public const string ForceField = "scifi/force-field";
        public const string Glitch = "scifi/glitch";
        public const string Hologram = "scifi/hologram";
        public const string Jetpack = "scifi/jetpack";
        public const string LaserGrid = "scifi/laser-grid";
        public const string Scanner = "scifi/scanner";
        public const string TeleporterPad = "scifi/teleporter-pad";
        public const string TractorBeam = "scifi/tractor-beam";
        public const string WarpIn = "scifi/warp-in";
        public const string WarpOut = "scifi/warp-out";
        public const string BlackHole = "shadow/black-hole";
        public const string Curse = "shadow/curse";
        public const string DarkExplosion = "shadow/dark-explosion";
        public const string Eclipse = "shadow/eclipse";
        public const string GraspingHands = "shadow/grasping-hands";
        public const string HexSigil = "shadow/hex-sigil";
        public const string LifeSteal = "shadow/life-steal";
        public const string NecroSkulls = "shadow/necro-skulls";
        public const string ShadowFlames = "shadow/shadow-flames";
        public const string ShadowTendrils = "shadow/shadow-tendrils";
        public const string SoulDrain = "shadow/soul-drain";
        public const string VoidOrb = "shadow/void-orb";
        public const string CoinDrop = "spawn/coin-drop";
        public const string Disintegrate = "spawn/disintegrate";
        public const string DissolveBurn = "spawn/dissolve-burn";
        public const string EggHatch = "spawn/egg-hatch";
        public const string Poof = "spawn/poof";
        public const string RespawnBeam = "spawn/respawn-beam";
        public const string ShatterDeath = "spawn/shatter-death";
        public const string SoulRise = "spawn/soul-rise";
        public const string SpawnPortal = "spawn/spawn-portal";
        public const string SummonRise = "spawn/summon-rise";
        public const string Bleeding = "status/bleeding";
        public const string Burning = "status/burning";
        public const string Charmed = "status/charmed";
        public const string Confused = "status/confused";
        public const string Cursed = "status/cursed";
        public const string Frozen = "status/frozen";
        public const string Haste = "status/haste";
        public const string Petrified = "status/petrified";
        public const string Poisoned = "status/poisoned";
        public const string Rage = "status/rage";
        public const string Sleep = "status/sleep";
        public const string Slowed = "status/slowed";
        public const string Stunned = "status/stunned";
        public const string Blinds = "transitions/blinds";
        public const string BurnAway = "transitions/burn-away";
        public const string CrtOff = "transitions/crt-off";
        public const string DiamondWipe = "transitions/diamond-wipe";
        public const string GlitchWipe = "transitions/glitch-wipe";
        public const string Iris = "transitions/iris";
        public const string PixelDissolve = "transitions/pixel-dissolve";
        public const string ShatterWipe = "transitions/shatter-wipe";
        public const string SlashWipe = "transitions/slash-wipe";
        public const string StarIris = "transitions/star-iris";
        public const string Achievement = "ui/achievement";
        public const string CoinCollect = "ui/coin-collect";
        public const string ComboCounter = "ui/combo-counter";
        public const string Confetti = "ui/confetti";
        public const string Countdown = "ui/countdown";
        public const string CritNumber = "ui/crit-number";
        public const string DamageNumber = "ui/damage-number";
        public const string Exclamation = "ui/exclamation";
        public const string HealthBarHit = "ui/health-bar-hit";
        public const string HeartLost = "ui/heart-lost";
        public const string LevelUp = "ui/level-up";
        public const string QuestComplete = "ui/quest-complete";
        public const string Bubbles = "water/bubbles";
        public const string Drip = "water/drip";
        public const string Fountain = "water/fountain";
        public const string Geyser = "water/geyser";
        public const string RainSplash = "water/rain-splash";
        public const string Ripples = "water/ripples";
        public const string Splash = "water/splash";
        public const string WaterJet = "water/water-jet";
        public const string WaterOrb = "water/water-orb";
        public const string Waterfall = "water/waterfall";
        public const string WaveCrash = "water/wave-crash";
        public const string Whirlpool = "water/whirlpool";
        public const string Aurora = "weather/aurora";
        public const string Blizzard = "weather/blizzard";
        public const string CherryBlossoms = "weather/cherry-blossoms";
        public const string Clouds = "weather/clouds";
        public const string FallingLeaves = "weather/falling-leaves";
        public const string Fireflies = "weather/fireflies";
        public const string Fog = "weather/fog";
        public const string GodRays = "weather/god-rays";
        public const string Rain = "weather/rain";
        public const string ShootingStars = "weather/shooting-stars";
        public const string Snow = "weather/snow";
        public const string Storm = "weather/storm";
        public const string ArcaneBeam = "arcane/arcane-beam";
        public const string ArcaneMissiles = "arcane/arcane-missiles";
        public const string ArcaneOrb = "arcane/arcane-orb";
        public const string BlinkIn = "arcane/blink-in";
        public const string BlinkOut = "arcane/blink-out";
        public const string ManaBurst = "arcane/mana-burst";
        public const string Portal = "arcane/portal";
        public const string RuneCircle = "arcane/rune-circle";
        public const string StarFall = "arcane/star-fall";
        public const string TimeStop = "arcane/time-stop";
        public const string Bat = "critters/bat";
        public const string Bird = "critters/bird";
        public const string Butterfly = "critters/butterfly";
        public const string Eyeball = "critters/eyeball";
        public const string FishSchool = "critters/fish-school";
        public const string FlyingSkull = "critters/flying-skull";
        public const string Frog = "critters/frog";
        public const string Ghost = "critters/ghost";
        public const string Jellyfish = "critters/jellyfish";
        public const string Slime = "critters/slime";
        public const string Snake = "critters/snake";
        public const string Wisp = "critters/wisp";
        public const string AcidSplash = "nature/acid-splash";
        public const string Boulder = "nature/boulder";
        public const string EarthSpike = "nature/earth-spike";
        public const string HealingBloom = "nature/healing-bloom";
        public const string LeafStorm = "nature/leaf-storm";
        public const string PoisonCloud = "nature/poison-cloud";
        public const string Quake = "nature/quake";
        public const string RootSnare = "nature/root-snare";
        public const string SporeBurst = "nature/spore-burst";
        public const string Thorns = "nature/thorns";
        public const string Tornado = "nature/tornado";
        public const string ToxicPuddle = "nature/toxic-puddle";
        public const string VineWhip = "nature/vine-whip";
        public const string ChestOpen = "pickups/chest-open";
        public const string CoinSpin = "pickups/coin-spin";
        public const string CollectBurst = "pickups/collect-burst";
        public const string CrystalShard = "pickups/crystal-shard";
        public const string GemSpin = "pickups/gem-spin";
        public const string HeartPickup = "pickups/heart-pickup";
        public const string KeyGlint = "pickups/key-glint";
        public const string LootBeam = "pickups/loot-beam";
        public const string Potion = "pickups/potion";
        public const string PowerStar = "pickups/power-star";
        public const string XpOrb = "pickups/xp-orb";
        public const string ArrowShot = "moves/arrow-shot";
        public const string DashStrike = "moves/dash-strike";
        public const string EarthStomp = "moves/earth-stomp";
        public const string GroundPound = "moves/ground-pound";
        public const string HolySmite = "moves/holy-smite";
        public const string IceLanceThrow = "moves/ice-lance-throw";
        public const string LightningCall = "moves/lightning-call";
        public const string MeteorCall = "moves/meteor-call";
        public const string PistolShots = "moves/pistol-shots";
        public const string RocketLauncher = "moves/rocket-launcher";
        public const string SwordCombo = "moves/sword-combo";
        public const string FireballThrow = "moves/fireball-throw";
        public const string Fireball = "fire/fireball";
        public const string FireRing = "fire/fire-ring";
        public const string FlamePillar = "fire/flame-pillar";
        public const string FireTornado = "fire/fire-tornado";
        public const string FireBreath = "fire/fire-breath";
        public const string Flamethrower = "fire/flamethrower";
        public const string Campfire = "fire/campfire";
        public const string Brazier = "fire/brazier";
        public const string Candle = "fire/candle";
        public const string Torch = "fire/torch";
        public const string SpiritFlame = "fire/spirit-flame";
        public const string Meteor = "fire/meteor";
        public const string DivineShield = "holy/divine-shield";
        public const string Blessing = "holy/blessing";
        public const string Halo = "holy/halo";
        public const string Heal = "holy/heal";
        public const string HealingRing = "holy/heal-aoe";
        public const string HolyPillar = "holy/holy-pillar";
        public const string Smite = "holy/smite";
        public const string Sunburst = "holy/sunburst";
        public const string FeatherBurst = "holy/feather-burst";
        public const string Resurrection = "holy/resurrection";
        public const string Shuriken = "original/shuriken";
        public const string HitSpark = "impacts/hit-spark";
        public const string HitFlash = "impacts/hit-flash";
        public const string Parry = "impacts/parry";
        public const string BluntHit = "impacts/blunt-hit";
        public const string BulletImpact = "impacts/bullet-impact";
        public const string Ricochet = "impacts/ricochet";
        public const string ShieldBlock = "impacts/shield-block";
        public const string BallLightning = "lightning/ball-lightning";
        public const string ChainLightning = "lightning/chain-lightning";
        public const string ChargeUp = "lightning/charge-up";
        public const string Electrified = "lightning/electrified";
        public const string LightningStrike = "lightning/lightning-strike";
        public const string PlasmaBall = "lightning/plasma-ball";
        public const string SparkArc = "lightning/spark-arc";
        public const string StormCloud = "lightning/storm-cloud";
        public const string TeslaCoil = "lightning/tesla-coil";
        public const string Thunderclap = "lightning/thunderclap";
        public const string ZapHit = "lightning/zap-hit";
        public const string HeavyLanding = "impacts/heavy-landing";
        public const string ImpactFrame = "impacts/impact-frame";
        public const string CriticalHit = "impacts/crit-hit";
        public const string GroundSlam = "impacts/ground-slam";
        public const string FrostNova = "ice/frost-nova";
        public const string IceSpikes = "ice/ice-spikes";
        public const string IceShatter = "ice/ice-shatter";
        public const string IceCrystal = "ice/ice-crystal";
        public const string SnowflakeBurst = "ice/snowflake-burst";
        public const string IcicleFall = "ice/icicle-fall";
        public const string IceLance = "ice/ice-lance";
        public const string FrostBreath = "ice/frost-breath";
        public const string BlizzardVortex = "ice/blizzard-vortex";
        public const string Freeze = "ice/freeze";
        public const string SpellCharge = "arcane/spell-charge";
        public const string MagicCircleCast = "arcane/magic-circle-cast";
        public const string SmallExplosion = "explosions/small-explosion";
        public const string BigExplosion = "explosions/big-explosion";
        public const string Nuke = "explosions/nuke";
        public const string BarrelExplosion = "explosions/barrel-explosion";
        public const string DirtExplosion = "explosions/dirt-explosion";
        public const string Grenade = "explosions/grenade";
        public const string SmokeBomb = "explosions/smoke-bomb";
        public const string Implosion = "explosions/implosion";
        public const string PlasmaExplosion = "explosions/plasma-explosion";
        public const string FireworkBurst = "explosions/firework-burst";
        public const string FireworkRocket = "explosions/firework-rocket";
        public const string CartoonPow = "explosions/cartoon-pow";

        private static readonly List<PixelFxDefinition> Catalog = new List<PixelFxDefinition>
        {
            new PixelFxDefinition(Resurrection, "Resurrection", "Holy", 5, 1.8f, ResurrectionEffect.Duration,
                (ResurrectionEffect.Width, ResurrectionEffect.Height, ResurrectionEffect.OriginX, ResurrectionEffect.OriginY),
                ResurrectionEffect.CreateRenderer,
                0x3b1d2a, 0x7a3a2c, 0xc4652e, 0xf0a040, 0xffd25e, 0xfff0a0, 0xfffbe0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ResurrectionEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(FeatherBurst, "Feather Burst", "Holy", 4, 0.33f, FeatherBurstEffect.Duration,
                (FeatherBurstEffect.Width, FeatherBurstEffect.Height, FeatherBurstEffect.OriginX, FeatherBurstEffect.OriginY),
                FeatherBurstEffect.CreateRenderer,
                0x4a4560, 0x7a7494, 0xaaa5c2, 0xd6d3e6, 0xf4f3fa, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = FeatherBurstEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Sunburst, "Sunburst", "Holy", 3, 0.6f, SunburstEffect.Duration,
                (SunburstEffect.Width, SunburstEffect.Height, SunburstEffect.OriginX, SunburstEffect.OriginY),
                SunburstEffect.CreateRenderer,
                0x3b1d2a, 0x7a3a2c, 0xc4652e, 0xf0a040, 0xffd25e, 0xfff0a0, 0xfffbe0, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                KeepUpright = true,
            },
            new PixelFxDefinition(Smite, "Smite", "Holy", 9, 0.6f, SmiteEffect.Duration,
                (SmiteEffect.Width, SmiteEffect.Height, SmiteEffect.OriginX, SmiteEffect.OriginY),
                SmiteEffect.CreateRenderer,
                0x3b1d2a, 0x7a3a2c, 0xc4652e, 0xf0a040, 0xffd25e, 0xfff0a0, 0xfffbe0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SmiteEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(HolyPillar, "Holy Pillar", "Holy", 3, 0.8f, HolyPillarEffect.Duration,
                (HolyPillarEffect.Width, HolyPillarEffect.Height, HolyPillarEffect.OriginX, HolyPillarEffect.OriginY),
                HolyPillarEffect.CreateRenderer,
                0x3b1d2a, 0x7a3a2c, 0xc4652e, 0xf0a040, 0xffd25e, 0xfff0a0, 0xfffbe0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HolyPillarEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(HealingRing, "Healing Ring", "Holy", 6, 0.6f, HealingRingEffect.Duration,
                (HealingRingEffect.Width, HealingRingEffect.Height, HealingRingEffect.OriginX, HealingRingEffect.OriginY),
                HealingRingEffect.CreateRenderer,
                0x0e2a24, 0x14472f, 0x1d6e3a, 0x2f9a45, 0x5cc654, 0xa0e46c, 0xdcffb4, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HealingRingEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Heal, "Heal", "Holy", 2, 0.6f, HealEffect.Duration,
                (HealEffect.Width, HealEffect.Height, HealEffect.OriginX, HealEffect.OriginY),
                HealEffect.CreateRenderer,
                0x3d2027, 0x7d3f35, 0xc97a4a, 0xf2b46a, 0xffd994, 0xfff0cf, 0xfffaf2, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HealEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Halo, "Halo", "Holy", 5, 8f / 30, HaloEffect.Duration,
                (HaloEffect.Width, HaloEffect.Height, HaloEffect.OriginX, HaloEffect.OriginY),
                HaloEffect.CreateRenderer,
                0x3b1d2a, 0x7a3a2c, 0xc4652e, 0xf0a040, 0xffd25e, 0xfff0a0, 0xfffbe0, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Blessing, "Blessing", "Holy", 7, 18f / 30, BlessingEffect.Duration,
                (BlessingEffect.Width, BlessingEffect.Height, BlessingEffect.OriginX, BlessingEffect.OriginY),
                BlessingEffect.CreateRenderer,
                0x3b1d2a, 0x7a3a2c, 0xc4652e, 0xf0a040, 0xffd25e, 0xfff0a0, 0xfffbe0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BlessingEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
            },
            new PixelFxDefinition(DivineShield, "Divine Shield", "Holy", 8, 18f / 30, DivineShieldEffect.Duration,
                (DivineShieldEffect.Width, DivineShieldEffect.Height, DivineShieldEffect.OriginX, DivineShieldEffect.OriginY),
                DivineShieldEffect.CreateRenderer,
                0x3b1d2a, 0x7a3a2c, 0xc4652e, 0xf0a040, 0xffd25e, 0xfff0a0, 0xfffbe0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = DivineShieldEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
            },
            new PixelFxDefinition(Candle, "Candle", "Fire", 2, 1.5f, CandleEffect.Duration,
                (CandleEffect.Width, CandleEffect.Height, CandleEffect.OriginX, CandleEffect.OriginY),
                CandleEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(Torch, "Torch", "Fire", 4, 0.4f, TorchEffect.Duration,
                (TorchEffect.Width, TorchEffect.Height, TorchEffect.OriginX, TorchEffect.OriginY),
                TorchEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                KeepUpright = true,
            },
            new PixelFxDefinition(SpiritFlame, "Spirit Flame", "Fire", 7, 0.6f, SpiritFlameEffect.Duration,
                (SpiritFlameEffect.Width, SpiritFlameEffect.Height, SpiritFlameEffect.OriginX, SpiritFlameEffect.OriginY),
                SpiritFlameEffect.CreateRenderer,
                0x040a16, 0x08203a, 0x0b3a52, 0x0f5e6e, 0x16908e, 0x2cc4b4, 0x7ef0dc, 0xc8fff2, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                KeepUpright = true,
            },
            new PixelFxDefinition(Brazier, "Brazier", "Fire", 8, 0.5f, BrazierEffect.Duration,
                (BrazierEffect.Width, BrazierEffect.Height, BrazierEffect.OriginX, BrazierEffect.OriginY),
                BrazierEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(Campfire, "Campfire", "Fire", 3, 0.5f, CampfireEffect.Duration,
                (CampfireEffect.Width, CampfireEffect.Height, CampfireEffect.OriginX, CampfireEffect.OriginY),
                CampfireEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(Flamethrower, "Flamethrower", "Fire", 3, 0.3f, FlamethrowerEffect.Duration,
                (FlamethrowerEffect.Width, FlamethrowerEffect.Height, FlamethrowerEffect.OriginX, FlamethrowerEffect.OriginY),
                FlamethrowerEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff),
            new PixelFxDefinition(FireBreath, "Fire Breath", "Fire", 6, 0.5f, FireBreathEffect.Duration,
                (FireBreathEffect.Width, FireBreathEffect.Height, FireBreathEffect.OriginX, FireBreathEffect.OriginY),
                FireBreathEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Upper,
            },
            new PixelFxDefinition(FireTornado, "Fire Tornado", "Fire", 4, 0.5f, FireTornadoEffect.Duration,
                (FireTornadoEffect.Width, FireTornadoEffect.Height, FireTornadoEffect.OriginX, FireTornadoEffect.OriginY),
                FireTornadoEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FireTornadoEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Meteor, "Meteor", "Fire", 9, 0.7f, MeteorEffect.Duration,
                (MeteorEffect.Width, MeteorEffect.Height, MeteorEffect.OriginX, MeteorEffect.OriginY),
                MeteorEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = MeteorEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(FlamePillar, "Flame Pillar", "Fire", 5, 0.8f, FlamePillarEffect.Duration,
                (FlamePillarEffect.Width, FlamePillarEffect.Height, FlamePillarEffect.OriginX, FlamePillarEffect.OriginY),
                FlamePillarEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FlamePillarEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(FireRing, "Fire Ring", "Fire", 6, 20f / 30, FireRingEffect.Duration,
                (FireRingEffect.Width, FireRingEffect.Height, FireRingEffect.OriginX, FireRingEffect.OriginY),
                FireRingEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FireRingEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(MagicCircleCast, "Magic Circle Cast", "Arcane", 6, 51f / 30, MagicCircleCastEffect.Duration,
                (MagicCircleCastEffect.Width, MagicCircleCastEffect.Height, MagicCircleCastEffect.OriginX, MagicCircleCastEffect.OriginY),
                MagicCircleCastEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = MagicCircleCastEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(SmallExplosion, "Small Explosion", "Explosions", 7, 6f / 30, SmallExplosionEffect.Duration,
                (SmallExplosionEffect.Width, SmallExplosionEffect.Height, SmallExplosionEffect.OriginX, SmallExplosionEffect.OriginY),
                SmallExplosionEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SmallExplosionEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(BigExplosion, "Big Explosion", "Explosions", 11, 12f / 30, BigExplosionEffect.Duration,
                (BigExplosionEffect.Width, BigExplosionEffect.Height, BigExplosionEffect.OriginX, BigExplosionEffect.OriginY),
                BigExplosionEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BigExplosionEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Nuke, "Nuke", "Explosions", 5, 26f / 30, NukeEffect.Duration,
                (NukeEffect.Width, NukeEffect.Height, NukeEffect.OriginX, NukeEffect.OriginY),
                NukeEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff, 0x8a7466)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = NukeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(BarrelExplosion, "Barrel Explosion", "Explosions", 8, 28f / 30, BarrelExplosionEffect.Duration,
                (BarrelExplosionEffect.Width, BarrelExplosionEffect.Height, BarrelExplosionEffect.OriginX, BarrelExplosionEffect.OriginY),
                BarrelExplosionEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BarrelExplosionEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(DirtExplosion, "Dirt Explosion", "Explosions", 3, 9f / 30, DirtExplosionEffect.Duration,
                (DirtExplosionEffect.Width, DirtExplosionEffect.Height, DirtExplosionEffect.OriginX, DirtExplosionEffect.OriginY),
                DirtExplosionEffect.CreateRenderer,
                0x1c1610, 0x33281c, 0x4f3f2c, 0x6e5a40, 0x927a58, 0xb89f78, 0xdcc8a2)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = DirtExplosionEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Grenade, "Grenade", "Explosions", 6, 52f / 30, GrenadeEffect.Duration,
                (GrenadeEffect.Width, GrenadeEffect.Height, GrenadeEffect.OriginX, GrenadeEffect.OriginY),
                GrenadeEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = GrenadeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(SmokeBomb, "Smoke Bomb", "Explosions", 3, 48f / 30, SmokeBombEffect.Duration,
                (SmokeBombEffect.Width, SmokeBombEffect.Height, SmokeBombEffect.OriginX, SmokeBombEffect.OriginY),
                SmokeBombEffect.CreateRenderer,
                0x0e0b14, 0x1e1828, 0x30283e, 0x463c58, 0x62567a, 0x867a9e, 0xaea4c4)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SmokeBombEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CartoonPow, "Cartoon POW", "Explosions", 5, 12f / 30, CartoonPowEffect.Duration,
                (CartoonPowEffect.Width, CartoonPowEffect.Height, CartoonPowEffect.OriginX, CartoonPowEffect.OriginY),
                CartoonPowEffect.CreateRenderer,
                0x1a0e14, 0x6e1a12, 0xc8361a, 0xf47a24, 0xffc23c, 0xfff07a, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                KeepUpright = true,
            },
            new PixelFxDefinition(Implosion, "Implosion", "Explosions", 2, 12f / 30, ImplosionEffect.Duration,
                (ImplosionEffect.Width, ImplosionEffect.Height, ImplosionEffect.OriginX, ImplosionEffect.OriginY),
                ImplosionEffect.CreateRenderer,
                0x0a0614, 0x1c1236, 0x3a2470, 0x6a44c0, 0xa080f0, 0xd8c8ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                KeepUpright = true,
            },
            new PixelFxDefinition(PlasmaExplosion, "Plasma Explosion", "Explosions", 7, 5f / 30, PlasmaExplosionEffect.Duration,
                (PlasmaExplosionEffect.Width, PlasmaExplosionEffect.Height, PlasmaExplosionEffect.OriginX, PlasmaExplosionEffect.OriginY),
                PlasmaExplosionEffect.CreateRenderer,
                0x0a0828, 0x1a1c6e, 0x2c3cc0, 0x4a7cf0, 0x7cc0ff, 0xc8ecff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = PlasmaExplosionEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(FireworkBurst, "Firework Burst", "Explosions", 9, 30f / 30, FireworkBurstEffect.Duration,
                (FireworkBurstEffect.Width, FireworkBurstEffect.Height, FireworkBurstEffect.OriginX, FireworkBurstEffect.OriginY),
                FireworkBurstEffect.CreateRenderer,
                0x3d0a33, 0x701560, 0xb0228f, 0xf53cd1, 0xff86e6, 0xffd2f6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = FireworkBurstEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(FireworkRocket, "Firework Rocket", "Explosions", 12, 51f / 30, FireworkRocketEffect.Duration,
                (FireworkRocketEffect.Width, FireworkRocketEffect.Height, FireworkRocketEffect.OriginX, FireworkRocketEffect.OriginY),
                FireworkRocketEffect.CreateRenderer,
                0x2a1406, 0x6a3a0c, 0xb8701a, 0xf0a830, 0xffd860, 0xfff2b0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FireworkRocketEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(SpellCharge, "Spell Charge", "Arcane", 5, 16f / 30, SpellChargeEffect.Duration,
                (SpellChargeEffect.Width, SpellChargeEffect.Height, SpellChargeEffect.OriginX, SpellChargeEffect.OriginY),
                SpellChargeEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(HeavyCleave, "Heavy Cleave", "Melee", 5, 0.37f, (float)HeavyCleaveEffect.Duration,
                (HeavyCleaveEffect.Width, HeavyCleaveEffect.Height, HeavyCleaveEffect.OriginX, HeavyCleaveEffect.OriginY),
                HeavyCleaveEffect.CreateRenderer,
                0x2a0c10, 0x5c1414, 0xa3241a, 0xe0481c, 0xff8a2a, 0xffc23d, 0xfff0a0, 0xffffff),
            new PixelFxDefinition(ClawSwipe, "Claw Swipe", "Melee", 8, 4f / 30, ClawSwipeEffect.Duration,
                (ClawSwipeEffect.Width, ClawSwipeEffect.Height, ClawSwipeEffect.OriginX, ClawSwipeEffect.OriginY),
                ClawSwipeEffect.CreateRenderer,
                0x2a0808, 0x5c0f12, 0xa51d1d, 0xe2401f, 0xff8a2a, 0xffd166, 0xfff3c4, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(DaggerFlurry, "Dagger Flurry", "Melee", 12, 13f / 30, DaggerFlurryEffect.Duration,
                (DaggerFlurryEffect.Width, DaggerFlurryEffect.Height, DaggerFlurryEffect.OriginX, DaggerFlurryEffect.OriginY),
                DaggerFlurryEffect.CreateRenderer,
                0x1b1630, 0x3a2f63, 0x6150a3, 0x9480d8, 0xc7b8f5, 0xefe9ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(DoubleSlash, "Double Slash", "Melee", 6, 6f / 30, DoubleSlashEffect.Duration,
                (DoubleSlashEffect.Width, DoubleSlashEffect.Height, DoubleSlashEffect.OriginX, DoubleSlashEffect.OriginY),
                DoubleSlashEffect.CreateRenderer,
                0x2a0a22, 0x5e1238, 0xa01f4e, 0xe0386a, 0xff86a6, 0xffd2dd, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(HammerSmash, "Hammer Smash", "Melee", 9, 7f / 30, HammerSmashEffect.Duration,
                (HammerSmashEffect.Width, HammerSmashEffect.Height, HammerSmashEffect.OriginX, HammerSmashEffect.OriginY),
                HammerSmashEffect.CreateRenderer,
                0x141834, 0x242c5c, 0x38479a, 0x5a72d0, 0x8fa8f0, 0xc4d4ff, 0xeef3ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HammerSmashEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(ScytheReap, "Scythe Reap", "Melee", 13, 14f / 30, ScytheReapEffect.Duration,
                (ScytheReapEffect.Width, ScytheReapEffect.Height, ScytheReapEffect.OriginX, ScytheReapEffect.OriginY),
                ScytheReapEffect.CreateRenderer,
                0x07040c, 0x140a22, 0x24113a, 0x3b1d58, 0x5a3a82, 0x7fd6c0, 0xd8fff2, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ScytheReapEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(SpearSweep, "Spear Sweep", "Melee", 10, 5f / 30, SpearSweepEffect.Duration,
                (SpearSweepEffect.Width, SpearSweepEffect.Height, SpearSweepEffect.OriginX, SpearSweepEffect.OriginY),
                SpearSweepEffect.CreateRenderer,
                0x0f2a2a, 0x18504a, 0x22806e, 0x3fb894, 0x8fe6c0, 0xdcfff0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SpearSweepEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(SpinSlash, "Spin Slash", "Melee", 3, 6f / 30, SpinSlashEffect.Duration,
                (SpinSlashEffect.Width, SpinSlashEffect.Height, SpinSlashEffect.OriginX, SpinSlashEffect.OriginY),
                SpinSlashEffect.CreateRenderer,
                0x16224a, 0x1f4a86, 0x2a7fc0, 0x48b8ec, 0x9fe2ff, 0xe2f7ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SpinSlashEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(SwordSlash, "Sword Slash", "Melee", 2, 3f / 30, SwordSlashEffect.Duration,
                (SwordSlashEffect.Width, SwordSlashEffect.Height, SwordSlashEffect.OriginX, SwordSlashEffect.OriginY),
                SwordSlashEffect.CreateRenderer,
                0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xb8c9e8, 0xe8f1ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(Thrust, "Thrust", "Melee", 4, 3f / 30, ThrustEffect.Duration,
                (ThrustEffect.Width, ThrustEffect.Height, ThrustEffect.OriginX, ThrustEffect.OriginY),
                ThrustEffect.CreateRenderer,
                0x2a1608, 0x6b3c10, 0xb8701a, 0xf0b42e, 0xffe27a, 0xfff6cf, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(Uppercut, "Uppercut", "Melee", 11, 4f / 30, UppercutEffect.Duration,
                (UppercutEffect.Width, UppercutEffect.Height, UppercutEffect.OriginX, UppercutEffect.OriginY),
                UppercutEffect.CreateRenderer,
                0x3a1408, 0x7a2a10, 0xc4501a, 0xf08a2a, 0xffc94a, 0xfff2a8, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(WhipCrack, "Whip Crack", "Melee", 3, 7f / 30, WhipCrackEffect.Duration,
                (WhipCrackEffect.Width, WhipCrackEffect.Height, WhipCrackEffect.OriginX, WhipCrackEffect.OriginY),
                WhipCrackEffect.CreateRenderer,
                0x2a1a10, 0x5c3a1e, 0x9c6a34, 0xd8a45a, 0xffd890, 0xfff4d6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(Fireball, "Fireball", "Fire", 5, 12f / 30, FireballEffect.Duration,
                (FireballEffect.Width, FireballEffect.Height, FireballEffect.OriginX, FireballEffect.OriginY),
                FireballEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff),
            new PixelFxDefinition(Arrow, "Arrow", "Projectiles", 3, 1f / 30, (float)ArrowEffect.Period,
                (ArrowEffect.Width, ArrowEffect.Height, ArrowEffect.OriginX, ArrowEffect.OriginY),
                ArrowEffect.CreateRenderer, 0x7a1f2c, 0xb8323c, 0xe8e2d6, 0xffffff),
            new PixelFxDefinition(BulletTracer, "Bullet Tracer", "Projectiles", 4, 6f / 30, (float)BulletTracerEffect.Period,
                (BulletTracerEffect.Width, BulletTracerEffect.Height, BulletTracerEffect.OriginX, BulletTracerEffect.OriginY),
                BulletTracerEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff),
            new PixelFxDefinition(CannonShot, "Cannon Shot", "Projectiles", 4, 2f / 30, CannonShotEffect.Duration,
                (CannonShotEffect.Width, CannonShotEffect.Height, CannonShotEffect.OriginX, CannonShotEffect.OriginY),
                CannonShotEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(EnergyDisc, "Energy Disc", "Projectiles", 5, 5f / 30, EnergyDiscEffect.Period,
                (EnergyDiscEffect.Width, EnergyDiscEffect.Height, EnergyDiscEffect.OriginX, EnergyDiscEffect.OriginY),
                EnergyDiscEffect.CreateRenderer,
                0x0a0f2e, 0x172a78, 0x2550d0, 0x3f8cff, 0x7cc8ff, 0xc8f0ff, 0xffffff),
            new PixelFxDefinition(SignalFlare, "Signal Flare", "Projectiles", 2, 26f / 30, SignalFlareEffect.Duration,
                (SignalFlareEffect.Width, SignalFlareEffect.Height, SignalFlareEffect.OriginX, SignalFlareEffect.OriginY),
                SignalFlareEffect.CreateRenderer,
                0x2a0610, 0x5c0d1c, 0x9a1428, 0xd8243a, 0xff4d5e, 0xff8a94, 0xffd0d4, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(HomingMissile, "Homing Missile", "Projectiles", 8, 37f / 30, HomingMissileEffect.Duration,
                (HomingMissileEffect.Width, HomingMissileEffect.Height, HomingMissileEffect.OriginX, HomingMissileEffect.OriginY),
                HomingMissileEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = HomingMissileEffect.CreateLayerRenderer,
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(LaserBolt, "Laser Bolt", "Projectiles", 2, 4f / 30, LaserBoltEffect.Period,
                (LaserBoltEffect.Width, LaserBoltEffect.Height, LaserBoltEffect.OriginX, LaserBoltEffect.OriginY),
                LaserBoltEffect.CreateRenderer,
                0x2a0610, 0x5c0d1c, 0x9a1428, 0xd8243a, 0xff4d5e, 0xff8a94, 0xffd0d4, 0xffffff),
            new PixelFxDefinition(MagicMissile, "Magic Missile", "Projectiles", 6, 19f / 30, MagicMissileEffect.Duration,
                (MagicMissileEffect.Width, MagicMissileEffect.Height, MagicMissileEffect.OriginX, MagicMissileEffect.OriginY),
                MagicMissileEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(PistolShot, "Pistol Shot", "Projectiles", 3, 0, PistolShotEffect.Duration,
                (PistolShotEffect.Width, PistolShotEffect.Height, PistolShotEffect.OriginX, PistolShotEffect.OriginY),
                PistolShotEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(ShotgunBlast, "Shotgun Blast", "Projectiles", 5, 0, ShotgunBlastEffect.Duration,
                (ShotgunBlastEffect.Width, ShotgunBlastEffect.Height, ShotgunBlastEffect.OriginX, ShotgunBlastEffect.OriginY),
                ShotgunBlastEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(SmgBurst, "SMG Burst", "Projectiles", 6, 0, SmgBurstEffect.Period,
                (SmgBurstEffect.Width, SmgBurstEffect.Height, SmgBurstEffect.OriginX, SmgBurstEffect.OriginY),
                SmgBurstEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(PlasmaShot, "Plasma Shot", "Projectiles", 3, 6f / 30, PlasmaShotEffect.Period,
                (PlasmaShotEffect.Width, PlasmaShotEffect.Height, PlasmaShotEffect.OriginX, PlasmaShotEffect.OriginY),
                PlasmaShotEffect.CreateRenderer,
                0x061a1c, 0x0b3b34, 0x0f6a4a, 0x18a05a, 0x3fd46a, 0x8cf57e, 0xd6ffc4, 0xffffff),
            new PixelFxDefinition(Rocket, "Rocket", "Projectiles", 5, 9f / 30, (float)RocketEffect.Period,
                (RocketEffect.Width, RocketEffect.Height, RocketEffect.OriginX, RocketEffect.OriginY),
                RocketEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff),
            new PixelFxDefinition(EmpBlast, "EMP Blast", "Sci-Fi", 33, 23f / 30, EmpBlastEffect.Duration,
                (EmpBlastEffect.Width, EmpBlastEffect.Height, EmpBlastEffect.OriginX, EmpBlastEffect.OriginY),
                EmpBlastEffect.CreateRenderer,
                0x0d0820, 0x1c1658, 0x2d2aa0, 0x3f55e8, 0x5a8eff, 0x9cc4ff, 0xdceaff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = EmpBlastEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(EnergyCore, "Energy Core", "Sci-Fi", 35, 6f / 30, (float)EnergyCoreEffect.Period,
                (EnergyCoreEffect.Width, EnergyCoreEffect.Height, EnergyCoreEffect.OriginX, EnergyCoreEffect.OriginY),
                EnergyCoreEffect.CreateRenderer,
                0x1a0516, 0x3d0a33, 0x701560, 0xb0228f, 0xf53cd1, 0xff86e6, 0xffd2f6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = EnergyCoreEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ForceField, "Force Field", "Sci-Fi", 5, 16f / 30, (float)ForceFieldEffect.Period,
                (ForceFieldEffect.Width, ForceFieldEffect.Height, ForceFieldEffect.OriginX, ForceFieldEffect.OriginY),
                ForceFieldEffect.CreateRenderer,
                0x0b1030, 0x152a63, 0x1d4f9e, 0x2582d2, 0x36b9ee, 0x8ae8ff, 0xd4fbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ForceFieldEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Glitch, "Glitch", "Sci-Fi", 7, 10f / 30, GlitchEffect.Period,
                (GlitchEffect.Width, GlitchEffect.Height, GlitchEffect.OriginX, GlitchEffect.OriginY),
                GlitchEffect.CreateRenderer,
                0x14101f, 0x3b1f5c, 0xff2e63, 0xff7aa8, 0x2ef2ff, 0xb4fbff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                UsesProjectedActorMask = true,
                ActorReplacement = ActorReplacementMode.SpriteOnly,
                KeepUpright = true,
            },
            new PixelFxDefinition(Hologram, "Hologram", "Sci-Fi", 21, 12f / 30, HologramEffect.Period,
                (HologramEffect.Width, HologramEffect.Height, HologramEffect.OriginX, HologramEffect.OriginY),
                HologramEffect.CreateRenderer,
                0x050c1e, 0x0a1f48, 0x123b80, 0x1d64b8, 0x2e98e8, 0x6cd0ff, 0xc8f0ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(Jetpack, "Jetpack", "Sci-Fi", 30, 8f / 30, JetpackEffect.Period,
                (JetpackEffect.Width, JetpackEffect.Height, JetpackEffect.OriginX, JetpackEffect.OriginY),
                JetpackEffect.CreateRenderer,
                0x2a0e12, 0x5c1818, 0xa02818, 0xe0501a, 0xff8a2a, 0xffc23d, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                KeepUpright = true,
            },
            new PixelFxDefinition(LaserGrid, "Laser Grid", "Sci-Fi", 31, 41f / 30, LaserGridEffect.Period,
                (LaserGridEffect.Width, LaserGridEffect.Height, LaserGridEffect.OriginX, LaserGridEffect.OriginY),
                LaserGridEffect.CreateRenderer,
                0x1a0408, 0x4a0a12, 0x8a1020, 0xd01c2a, 0xff4a4a, 0xff9a90, 0xffe4e0, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(Scanner, "Scanner", "Sci-Fi", 22, 1f, ScannerEffect.Period,
                (ScannerEffect.Width, ScannerEffect.Height, ScannerEffect.OriginX, ScannerEffect.OriginY),
                ScannerEffect.CreateRenderer,
                0x03140a, 0x06301a, 0x0c5a2c, 0x16893e, 0x2cc256, 0x7cf08c, 0xd0ffd4, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(TeleporterPad, "Teleporter Pad", "Sci-Fi", 26, 10f / 30, (float)TeleporterPadEffect.Period,
                (TeleporterPadEffect.Width, TeleporterPadEffect.Height, TeleporterPadEffect.OriginX, TeleporterPadEffect.OriginY),
                TeleporterPadEffect.CreateRenderer,
                0x120a26, 0x26145a, 0x3c2296, 0x5a3ad2, 0x7f66f0, 0xb4a2ff, 0xe6deff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = TeleporterPadEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(TractorBeam, "Tractor Beam", "Sci-Fi", 9, 30f / 30, (float)TractorBeamEffect.Period,
                (TractorBeamEffect.Width, TractorBeamEffect.Height, TractorBeamEffect.OriginX, TractorBeamEffect.OriginY),
                TractorBeamEffect.CreateRenderer,
                0x06161a, 0x0b2e33, 0x11505a, 0x1a7f84, 0x2bb5a8, 0x7ef0c8, 0xd6fff0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = TractorBeamEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(WarpIn, "Warp In", "Sci-Fi", 3, 32f / 30, WarpInEffect.Duration,
                (WarpInEffect.Width, WarpInEffect.Height, WarpInEffect.OriginX, WarpInEffect.OriginY),
                WarpInEffect.CreateRenderer,
                0x0b1030, 0x152a63, 0x1d4f9e, 0x2582d2, 0x36b9ee, 0x8ae8ff, 0xd4fbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = WarpInEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(WarpOut, "Warp Out", "Sci-Fi", 4, 22f / 30, WarpOutEffect.Duration,
                (WarpOutEffect.Width, WarpOutEffect.Height, WarpOutEffect.OriginX, WarpOutEffect.OriginY),
                WarpOutEffect.CreateRenderer,
                0x0b1030, 0x152a63, 0x1d4f9e, 0x2582d2, 0x36b9ee, 0x8ae8ff, 0xd4fbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = WarpOutEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(BlackHole, "Black Hole", "Shadow", 4, 0f, BlackHoleEffect.Period,
                (BlackHoleEffect.Width, BlackHoleEffect.Height, BlackHoleEffect.OriginX, BlackHoleEffect.OriginY),
                BlackHoleEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BlackHoleEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Curse, "Curse", "Shadow", 9, 36f / 30, CurseEffect.Duration,
                (CurseEffect.Width, CurseEffect.Height, CurseEffect.OriginX, CurseEffect.OriginY),
                CurseEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CurseEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(DarkExplosion, "Dark Explosion", "Shadow", 6, 18f / 30, DarkExplosionEffect.Duration,
                (DarkExplosionEffect.Width, DarkExplosionEffect.Height, DarkExplosionEffect.OriginX, DarkExplosionEffect.OriginY),
                DarkExplosionEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = DarkExplosionEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Eclipse, "Eclipse", "Shadow", 3, 0f, EclipseEffect.Period,
                (EclipseEffect.Width, EclipseEffect.Height, EclipseEffect.OriginX, EclipseEffect.OriginY),
                EclipseEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = EclipseEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(GraspingHands, "Grasping Hands", "Shadow", 5, 24f / 30, GraspingHandsEffect.Duration,
                (GraspingHandsEffect.Width, GraspingHandsEffect.Height, GraspingHandsEffect.OriginX, GraspingHandsEffect.OriginY),
                GraspingHandsEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = GraspingHandsEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(HexSigil, "Hex Sigil", "Shadow", 7, 65f / 30, HexSigilEffect.Duration,
                (HexSigilEffect.Width, HexSigilEffect.Height, HexSigilEffect.OriginX, HexSigilEffect.OriginY),
                HexSigilEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HexSigilEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(LifeSteal, "Life Steal", "Shadow", 11, 24f / 30, LifeStealEffect.Duration,
                (LifeStealEffect.Width, LifeStealEffect.Height, LifeStealEffect.OriginX, LifeStealEffect.OriginY),
                LifeStealEffect.CreateRenderer,
                0x14040a, 0x3a0a14, 0x6a101c, 0xa01824, 0xd42a30, 0xff5a50, 0xff9a8a, 0xffe6de)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = LifeStealEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(NecroSkulls, "Necro Skulls", "Shadow", 6, 12f / 30, NecroSkullsEffect.Period,
                (NecroSkullsEffect.Width, NecroSkullsEffect.Height, NecroSkullsEffect.OriginX, NecroSkullsEffect.OriginY),
                NecroSkullsEffect.CreateRenderer,
                0x040e10, 0x0a2228, 0x0f3d44, 0x16615f, 0x23907f, 0x45c4a0, 0x9af0c8, 0xe8fff4)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = NecroSkullsEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ShadowFlames, "Shadow Flames", "Shadow", 12, 12f / 30, ShadowFlamesEffect.Period,
                (ShadowFlamesEffect.Width, ShadowFlamesEffect.Height, ShadowFlamesEffect.OriginX, ShadowFlamesEffect.OriginY),
                ShadowFlamesEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ShadowFlamesEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ShadowTendrils, "Shadow Tendrils", "Shadow", 3, 30f / 30, ShadowTendrilsEffect.Duration,
                (ShadowTendrilsEffect.Width, ShadowTendrilsEffect.Height, ShadowTendrilsEffect.OriginX, ShadowTendrilsEffect.OriginY),
                ShadowTendrilsEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ShadowTendrilsEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(SoulDrain, "Soul Drain", "Shadow", 8, 1f, SoulDrainEffect.Period,
                (SoulDrainEffect.Width, SoulDrainEffect.Height, SoulDrainEffect.OriginX, SoulDrainEffect.OriginY),
                SoulDrainEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SoulDrainEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(VoidOrb, "Void Orb", "Shadow", 5, 19f / 30, VoidOrbEffect.Period,
                (VoidOrbEffect.Width, VoidOrbEffect.Height, VoidOrbEffect.OriginX, VoidOrbEffect.OriginY),
                VoidOrbEffect.CreateRenderer,
                0x06040b, 0x150c26, 0x2a1150, 0x461a84, 0x6f2cc0, 0x9d5cec, 0xcfa6ff, 0xf6eaff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = VoidOrbEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CoinDrop, "Coin Drop", "Spawn", 23, 11f / 30, CoinDropEffect.Duration,
                (CoinDropEffect.Width, CoinDropEffect.Height, CoinDropEffect.OriginX, CoinDropEffect.OriginY),
                CoinDropEffect.CreateRenderer,
                0x2a1606, 0x5c3208, 0x9a5a0c, 0xd48c14, 0xf5b82a, 0xffe066, 0xfff6c4, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CoinDropEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Disintegrate, "Disintegrate", "Spawn", 5, 29f / 30, DisintegrateEffect.Duration,
                (DisintegrateEffect.Width, DisintegrateEffect.Height, DisintegrateEffect.OriginX, DisintegrateEffect.OriginY),
                DisintegrateEffect.CreateRenderer,
                0x120a26, 0x2a1658, 0x3d2f9c, 0x3f68d4, 0x3fa8ec, 0x86e0ff, 0xd6f8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = DisintegrateEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(DissolveBurn, "Dissolve Burn", "Spawn", 16, 28f / 30, DissolveBurnEffect.Duration,
                (DissolveBurnEffect.Width, DissolveBurnEffect.Height, DissolveBurnEffect.OriginX, DissolveBurnEffect.OriginY),
                DissolveBurnEffect.CreateRenderer,
                0x2a0e08, 0x5a1a0c, 0xa8320f, 0xe8601a, 0xff9a2e, 0xffd25a, 0xfff3c0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = DissolveBurnEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(EggHatch, "Egg Hatch", "Spawn", 31, 48f / 30, EggHatchEffect.Duration,
                (EggHatchEffect.Width, EggHatchEffect.Height, EggHatchEffect.OriginX, EggHatchEffect.OriginY),
                EggHatchEffect.CreateRenderer,
                0x1e1826, 0x4a3e52, 0x857684, 0xc4b4ac, 0xece0d2, 0xfffaf0)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = EggHatchEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Poof, "Poof", "Spawn", 21, 7f / 30, PoofEffect.Duration,
                (PoofEffect.Width, PoofEffect.Height, PoofEffect.OriginX, PoofEffect.OriginY),
                PoofEffect.CreateRenderer,
                0x2a2440, 0x5e5878, 0x9a94b4, 0xcdc8e0, 0xf2f0fa, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = PoofEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(RespawnBeam, "Respawn Beam", "Spawn", 12, 29f / 30, RespawnBeamEffect.Duration,
                (RespawnBeamEffect.Width, RespawnBeamEffect.Height, RespawnBeamEffect.OriginX, RespawnBeamEffect.OriginY),
                RespawnBeamEffect.CreateRenderer,
                0x061e1b, 0x0c3e36, 0x136a5a, 0x1f9c80, 0x45d1a8, 0xa8f5d8, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = RespawnBeamEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(ShatterDeath, "Shatter Death", "Spawn", 14, 27f / 30, ShatterDeathEffect.Duration,
                (ShatterDeathEffect.Width, ShatterDeathEffect.Height, ShatterDeathEffect.OriginX, ShatterDeathEffect.OriginY),
                ShatterDeathEffect.CreateRenderer,
                0x0e1636, 0x1a2f66, 0x2557a3, 0x3488d6, 0x5fc0f0, 0xa2e6ff, 0xdcf8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ShatterDeathEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(SoulRise, "Soul Rise", "Spawn", 27, 45f / 30, SoulRiseEffect.Duration,
                (SoulRiseEffect.Width, SoulRiseEffect.Height, SoulRiseEffect.OriginX, SoulRiseEffect.OriginY),
                SoulRiseEffect.CreateRenderer,
                0x101a33, 0x1f3563, 0x35609e, 0x5c96d4, 0x94c8f0, 0xd2f0ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SoulRiseEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(SpawnPortal, "Spawn Portal", "Spawn", 6, 35f / 30, SpawnPortalEffect.Duration,
                (SpawnPortalEffect.Width, SpawnPortalEffect.Height, SpawnPortalEffect.OriginX, SpawnPortalEffect.OriginY),
                SpawnPortalEffect.CreateRenderer,
                0x12081f, 0x2a0f4d, 0x481b8c, 0x7330d0, 0xa35cff, 0xcf9bff, 0xf1dcff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SpawnPortalEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(SummonRise, "Summon Rise", "Spawn", 9, 70f / 30, SummonRiseEffect.Duration,
                (SummonRiseEffect.Width, SummonRiseEffect.Height, SummonRiseEffect.OriginX, SummonRiseEffect.OriginY),
                SummonRiseEffect.CreateRenderer,
                0x1a0608, 0x3d0c0c, 0x7a1a10, 0xc0381a, 0xf06a1e, 0xffae3a, 0xffe08a, 0xffffff,
                0x060409, 0x0e0913, 0x170f1e, 0x211628, 0x2d2036,
                0x0c080c, 0x201820, 0x352a32, 0x4e3f48, 0x6e5c64,
                0x1a1424, 0x2b2639, 0x4a4263, 0x6c6488, 0x9a91b4)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SummonRiseEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Bleeding, "Bleeding", "Status", BleedingEffect.DefaultSeed, 2f / 30, (float)BleedingEffect.Period,
                (BleedingEffect.Width, BleedingEffect.Height, BleedingEffect.OriginX, BleedingEffect.OriginY),
                BleedingEffect.CreateRenderer,
                0x350711, 0x5e0c1b, 0x931327, 0xc71e33, 0xf2384a, 0xff8a7a)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BleedingEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Burning, "Burning", "Status", 3, 4f / 30, (float)BurningEffect.Period,
                (BurningEffect.Width, BurningEffect.Height, BurningEffect.OriginX, BurningEffect.OriginY),
                BurningEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff,
                0x120c0a, 0x2a1a14, 0x4a2c1c, 0x5b5566)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BurningEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(Charmed, "Charmed", "Status", 8, 2f / 30, (float)CharmedEffect.Period,
                (CharmedEffect.Width, CharmedEffect.Height, CharmedEffect.OriginX, CharmedEffect.OriginY),
                CharmedEffect.CreateRenderer,
                0x3a0a1e, 0x7a1238, 0xc4245a, 0xf04e86, 0xff8ab0, 0xffc8da, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CharmedEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Confused, "Confused", "Status", 6, 3f / 30, (float)ConfusedEffect.Period,
                (ConfusedEffect.Width, ConfusedEffect.Height, ConfusedEffect.OriginX, ConfusedEffect.OriginY),
                ConfusedEffect.CreateRenderer,
                0x1e0f2e, 0x4b2070, 0x8a3ab0, 0xc66ae0, 0xf0a8ff, 0xffffff, 0x2a1608, 0xb0701a, 0xffd84a, 0xfff4b8)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ConfusedEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Cursed, "Cursed", "Status", 9, 29f / 30, (float)CursedEffect.Period,
                (CursedEffect.Width, CursedEffect.Height, CursedEffect.OriginX, CursedEffect.OriginY),
                CursedEffect.CreateRenderer,
                0x0c0612, 0x1f0f2e, 0x3a1a55, 0x5e2a85, 0x8a3fc0, 0xb86ef0, 0xe0b0ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CursedEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Frozen, "Frozen", "Status", 4, 18f / 30, (float)FrozenEffect.Period,
                (FrozenEffect.Width, FrozenEffect.Height, FrozenEffect.OriginX, FrozenEffect.OriginY),
                FrozenEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FrozenEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(Haste, "Haste", "Status", 4, 7f / 30, (float)HasteEffect.Period,
                (HasteEffect.Width, HasteEffect.Height, HasteEffect.OriginX, HasteEffect.OriginY),
                HasteEffect.CreateRenderer,
                0x4c25ab, 0x773ae4, 0x5b6cff, 0x5eb0ff, 0xa3dcff, 0xccf6ff, 0xffffff, 0x8a8090)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HasteEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Petrified, "Petrified", "Status", 3, 60f / 30, (float)PetrifiedEffect.Period,
                (PetrifiedEffect.Width, PetrifiedEffect.Height, PetrifiedEffect.OriginX, PetrifiedEffect.OriginY),
                PetrifiedEffect.CreateRenderer,
                0x16141c, 0x2a2733, 0x433f4d, 0x5f5a6a, 0x7d7889, 0xa29dab, 0xcdc8d2, 0xf0edf3)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = PetrifiedEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(Poisoned, "Poisoned", "Status", 5, 6f / 30, (float)PoisonedEffect.Period,
                (PoisonedEffect.Width, PoisonedEffect.Height, PoisonedEffect.OriginX, PoisonedEffect.OriginY),
                PoisonedEffect.CreateRenderer,
                0x0e1d14, 0x173320, 0x23552e, 0x318232, 0x55b92f, 0x8eea3f, 0xcfff63, 0xf6ffc2, 0x2c1a3a)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = PoisonedEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(Rage, "Rage", "Status", 6, 3f / 30, (float)RageEffect.Period,
                (RageEffect.Width, RageEffect.Height, RageEffect.OriginX, RageEffect.OriginY),
                RageEffect.CreateRenderer,
                0x1a0208, 0x4a0612, 0x8a0c1c, 0xc81828, 0xff3040, 0xff7a7a, 0xffc8c8, 0xffffff, 0x5a0a0a, 0xc8281a, 0xff7a2a, 0xffd27a, 0xf2e8ee)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = RageEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(Sleep, "Sleep", "Status", 3, 12f / 30, (float)SleepEffect.Period,
                (SleepEffect.Width, SleepEffect.Height, SleepEffect.OriginX, SleepEffect.OriginY),
                SleepEffect.CreateRenderer,
                0x1a1636, 0x3c3a7a, 0x6f78c8, 0xa9b8f0, 0xdfe6ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SleepEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Slowed, "Slowed", "Status", 7, 14f / 30, (float)SlowedEffect.Period,
                (SlowedEffect.Width, SlowedEffect.Height, SlowedEffect.OriginX, SlowedEffect.OriginY),
                SlowedEffect.CreateRenderer,
                0x081a24, 0x0e3446, 0x165a6e, 0x2a8a9a, 0x52bcc4, 0x9ee6e0, 0xe2fff8, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SlowedEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Stunned, "Stunned", "Status", 2, 7f / 30, (float)StunnedEffect.Period,
                (StunnedEffect.Width, StunnedEffect.Height, StunnedEffect.OriginX, StunnedEffect.OriginY),
                StunnedEffect.CreateRenderer,
                0x3a1e0c, 0x8a4a12, 0xd88a1c, 0xf5c030, 0xffe36e, 0xfff6c8, 0xffffff, 0x1a1422, 0x6a7fae, 0xb8c8e8, 0xf4f8ff, 0xffae35)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = StunnedEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(Blinds, "Blinds", "Transitions", 1, 10f / 30, (float)BlindsEffect.Period,
                (BlindsEffect.Width, BlindsEffect.Height, BlindsEffect.OriginX, BlindsEffect.OriginY),
                BlindsEffect.CreateRenderer,
                0x1a120c, 0x33241a, 0x5a4030, 0x8a6848, 0xc09a6a, 0xe8cc98, 0xfff0cc, 0xffffff)
            {
                CreateLayerRenderer = BlindsEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(BurnAway, "Burn Away", "Transitions", 3, 23f / 30, (float)BurnAwayEffect.Period,
                (BurnAwayEffect.Width, BurnAwayEffect.Height, BurnAwayEffect.OriginX, BurnAwayEffect.OriginY),
                BurnAwayEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                CreateLayerRenderer = BurnAwayEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CrtOff, "CRT Off", "Transitions", 1, 13f / 30, (float)CrtOffEffect.Period,
                (CrtOffEffect.Width, CrtOffEffect.Height, CrtOffEffect.OriginX, CrtOffEffect.OriginY),
                CrtOffEffect.CreateRenderer,
                0x060a14, 0x0e1a33, 0x1a3360, 0x2a5a9a, 0x4a8fd0, 0x8cc4f0, 0xd4ecff, 0xffffff)
            {
                CreateLayerRenderer = CrtOffEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(DiamondWipe, "Diamond Wipe", "Transitions", 1, 13f / 30, (float)DiamondWipeEffect.Period,
                (DiamondWipeEffect.Width, DiamondWipeEffect.Height, DiamondWipeEffect.OriginX, DiamondWipeEffect.OriginY),
                DiamondWipeEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                CreateLayerRenderer = DiamondWipeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(GlitchWipe, "Glitch Wipe", "Transitions", 1, 12f / 30, (float)GlitchWipeEffect.Period,
                (GlitchWipeEffect.Width, GlitchWipeEffect.Height, GlitchWipeEffect.OriginX, GlitchWipeEffect.OriginY),
                GlitchWipeEffect.CreateRenderer,
                0x041418, 0x08303a, 0x0c5260, 0x108088, 0x18b4b0, 0x4ce8d8, 0xb4fff0, 0xffffff, 0xff2d6f)
            {
                CreateLayerRenderer = GlitchWipeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Iris, "Iris", "Transitions", 1, 14f / 30, (float)IrisEffect.Period,
                (IrisEffect.Width, IrisEffect.Height, IrisEffect.OriginX, IrisEffect.OriginY),
                IrisEffect.CreateRenderer,
                0x1c140c, 0x3b2a18, 0x6e5233, 0xa8875a, 0xd9bd8a, 0xf3e2bd, 0xfff7e8, 0xffffff)
            {
                CreateLayerRenderer = IrisEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(PixelDissolve, "Pixel Dissolve", "Transitions", 1, 14f / 30, (float)PixelDissolveEffect.Period,
                (PixelDissolveEffect.Width, PixelDissolveEffect.Height, PixelDissolveEffect.OriginX, PixelDissolveEffect.OriginY),
                PixelDissolveEffect.CreateRenderer,
                0x1a0516, 0x3d0a33, 0x701560, 0xb0228f, 0xf53cd1, 0xff86e6, 0xffd2f6, 0xffffff)
            {
                CreateLayerRenderer = PixelDissolveEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ShatterWipe, "Shatter Wipe", "Transitions", 2, 46f / 30, (float)ShatterWipeEffect.Period,
                (ShatterWipeEffect.Width, ShatterWipeEffect.Height, ShatterWipeEffect.OriginX, ShatterWipeEffect.OriginY),
                ShatterWipeEffect.CreateRenderer,
                0x0c1430, 0x162c5c, 0x1f4f94, 0x2f7fcc, 0x58b4ec, 0x9bdcff, 0xd8f4ff, 0xffffff)
            {
                CreateLayerRenderer = ShatterWipeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(SlashWipe, "Slash Wipe", "Transitions", 2, 9f / 30, (float)SlashWipeEffect.Period,
                (SlashWipeEffect.Width, SlashWipeEffect.Height, SlashWipeEffect.OriginX, SlashWipeEffect.OriginY),
                SlashWipeEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xb8c9e8, 0xe8f1ff, 0xffffff, 0xfff3a6, 0xffe26b, 0xff8a2a, 0xf2561d)
            {
                CreateLayerRenderer = SlashWipeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(StarIris, "Star Iris", "Transitions", 1, 12f / 30, (float)StarIrisEffect.Period,
                (StarIrisEffect.Width, StarIrisEffect.Height, StarIrisEffect.OriginX, StarIrisEffect.OriginY),
                StarIrisEffect.CreateRenderer,
                0x1e1206, 0x4a2c08, 0x86520c, 0xc48412, 0xf0b424, 0xffe066, 0xfff6c4, 0xffffff)
            {
                CreateLayerRenderer = StarIrisEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Achievement, "Achievement", "UI", 9, 32f / 30, (float)AchievementEffect.Period,
                (AchievementEffect.Width, AchievementEffect.Height, AchievementEffect.OriginX, AchievementEffect.OriginY),
                AchievementEffect.CreateRenderer,
                0x2a1405, 0x5c3008, 0x9a5a0e, 0xd48e18, 0xf5b92c, 0xffde5e, 0xfff4bc, 0xffffff, 0x0c1430, 0x1f3a7a, 0x2f66c4, 0x5aa0f0, 0xa6d4ff)
            {
                CreateLayerRenderer = AchievementEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CoinCollect, "Coin Collect", "UI", 4, 15f / 30, (float)CoinCollectEffect.Period,
                (CoinCollectEffect.Width, CoinCollectEffect.Height, CoinCollectEffect.OriginX, CoinCollectEffect.OriginY),
                CoinCollectEffect.CreateRenderer,
                0x2a1405, 0x5c3008, 0x9a5a0e, 0xd48e18, 0xf5b92c, 0xffde5e, 0xfff4bc, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CoinCollectEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ComboCounter, "Combo Counter", "UI", 6, 12f / 30, (float)ComboCounterEffect.Period,
                (ComboCounterEffect.Width, ComboCounterEffect.Height, ComboCounterEffect.OriginX, ComboCounterEffect.OriginY),
                ComboCounterEffect.CreateRenderer,
                0x1a0516, 0x3d0a33, 0x701560, 0xb0228f, 0xf53cd1, 0xff86e6, 0xffd2f6, 0xffffff)
            {
                CreateLayerRenderer = ComboCounterEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Confetti, "Confetti", "UI", 11, 18f / 30, (float)ConfettiEffect.Period,
                (ConfettiEffect.Width, ConfettiEffect.Height, ConfettiEffect.OriginX, ConfettiEffect.OriginY),
                ConfettiEffect.CreateRenderer,
                0xff4a5a, 0xff9a2a, 0xffe03c, 0x5ad84a, 0x3cc8ff, 0x7a6cff, 0xf53cd1)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ConfettiEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Countdown, "Countdown", "UI", 5, 26f / 30, (float)CountdownEffect.Period,
                (CountdownEffect.Width, CountdownEffect.Height, CountdownEffect.OriginX, CountdownEffect.OriginY),
                CountdownEffect.CreateRenderer,
                0x0a1030, 0x142a66, 0x1f4fae, 0x2f86e6, 0x5cc4ff, 0xa8e8ff, 0xe6fbff, 0xffffff, 0x0b2410, 0x16501c, 0x22882a, 0x3cc23a, 0x7ee84c, 0xc4ff8a, 0xf0ffd6, 0xffffff)
            {
                CreateLayerRenderer = CountdownEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CritNumber, "Crit Number", "UI", 3, 13f / 30, (float)CritNumberEffect.Period,
                (CritNumberEffect.Width, CritNumberEffect.Height, CritNumberEffect.OriginX, CritNumberEffect.OriginY),
                CritNumberEffect.CreateRenderer,
                0x2a0710, 0x5e0f16, 0xa3191c, 0xe0401c, 0xff7b22, 0xffb93b, 0xffe68a, 0xffffff)
            {
                CreateLayerRenderer = CritNumberEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(DamageNumber, "Damage Number", "UI", 2, 7f / 30, (float)DamageNumberEffect.Period,
                (DamageNumberEffect.Width, DamageNumberEffect.Height, DamageNumberEffect.OriginX, DamageNumberEffect.OriginY),
                DamageNumberEffect.CreateRenderer,
                0x1a0508, 0x4a0b12, 0x8c1420, 0xd42a2e, 0xff5a4a, 0xff9a86, 0xffd8cc, 0xffffff)
            {
                CreateLayerRenderer = DamageNumberEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Exclamation, "Exclamation", "UI", 3, 5f / 30, (float)ExclamationEffect.Period,
                (ExclamationEffect.Width, ExclamationEffect.Height, ExclamationEffect.OriginX, ExclamationEffect.OriginY),
                ExclamationEffect.CreateRenderer,
                0x2a1405, 0x6a2e06, 0xb85a0a, 0xf08c14, 0xffc23a, 0xffe580, 0xfff6c8, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ExclamationEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(HealthBarHit, "Health Bar Hit", "UI", 3, 22f / 30, (float)HealthBarHitEffect.Period,
                (HealthBarHitEffect.Width, HealthBarHitEffect.Height, HealthBarHitEffect.OriginX, HealthBarHitEffect.OriginY),
                HealthBarHitEffect.CreateRenderer,
                0x1a0508, 0x4a0b12, 0x8c1420, 0xd42a2e, 0xff5a4a, 0xff9a86, 0xffd8cc, 0xffffff)
            {
                CreateLayerRenderer = HealthBarHitEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(HeartLost, "Heart Lost", "UI", 5, 19f / 30, (float)HeartLostEffect.Period,
                (HeartLostEffect.Width, HeartLostEffect.Height, HeartLostEffect.OriginX, HeartLostEffect.OriginY),
                HeartLostEffect.CreateRenderer,
                0x1a0508, 0x4a0b12, 0x8c1420, 0xd42a2e, 0xff5a4a, 0xff9a86, 0xffd8cc, 0xffffff)
            {
                CreateLayerRenderer = HeartLostEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(LevelUp, "Level Up", "UI", 5, 30f / 30, (float)LevelUpEffect.Period,
                (LevelUpEffect.Width, LevelUpEffect.Height, LevelUpEffect.OriginX, LevelUpEffect.OriginY),
                LevelUpEffect.CreateRenderer,
                0x2a1405, 0x5c3008, 0x9a5a0e, 0xd48e18, 0xf5b92c, 0xffde5e, 0xfff4bc, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = LevelUpEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(QuestComplete, "Quest Complete", "UI", 8, 39f / 30, (float)QuestCompleteEffect.Period,
                (QuestCompleteEffect.Width, QuestCompleteEffect.Height, QuestCompleteEffect.OriginX, QuestCompleteEffect.OriginY),
                QuestCompleteEffect.CreateRenderer,
                0x2a1405, 0x5c3008, 0x9a5a0e, 0xd48e18, 0xf5b92c, 0xffde5e, 0xfff4bc, 0xffffff, 0x1e0608, 0x45101a, 0x7a1a26, 0xad2632, 0xd8433f, 0xf27a5e, 0xffb79a)
            {
                CreateLayerRenderer = QuestCompleteEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Bubbles, "Bubbles", "Water", 4, 34f / 30, (float)BubblesEffect.Period,
                (BubblesEffect.Width, BubblesEffect.Height, BubblesEffect.OriginX, BubblesEffect.OriginY),
                BubblesEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BubblesEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Drip, "Drip", "Water", 1, 32f / 30, (float)DripEffect.Period,
                (DripEffect.Width, DripEffect.Height, DripEffect.OriginX, DripEffect.OriginY),
                DripEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = DripEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Fountain, "Fountain", "Water", 3, 17f / 30, (float)FountainEffect.Period,
                (FountainEffect.Width, FountainEffect.Height, FountainEffect.OriginX, FountainEffect.OriginY),
                FountainEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FountainEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Geyser, "Geyser", "Water", 4, 56f / 30, (float)GeyserEffect.Period,
                (GeyserEffect.Width, GeyserEffect.Height, GeyserEffect.OriginX, GeyserEffect.OriginY),
                GeyserEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = GeyserEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(RainSplash, "Rain Splash", "Water", 9, 23f / 30, (float)RainSplashEffect.Period,
                (RainSplashEffect.Width, RainSplashEffect.Height, RainSplashEffect.OriginX, RainSplashEffect.OriginY),
                RainSplashEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = RainSplashEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Ripples, "Ripples", "Water", 2, 19f / 30, (float)RipplesEffect.Period,
                (RipplesEffect.Width, RipplesEffect.Height, RipplesEffect.OriginX, RipplesEffect.OriginY),
                RipplesEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = RipplesEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Splash, "Splash", "Water", 3, 8f / 30, (float)SplashEffect.Period,
                (SplashEffect.Width, SplashEffect.Height, SplashEffect.OriginX, SplashEffect.OriginY),
                SplashEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SplashEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(WaterJet, "Water Jet", "Water", 3, 12f / 30, (float)WaterJetEffect.Period,
                (WaterJetEffect.Width, WaterJetEffect.Height, WaterJetEffect.OriginX, WaterJetEffect.OriginY),
                WaterJetEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                CreateLayerRenderer = WaterJetEffect.CreateLayerRenderer,
                KeepUpright = false,
            },
            new PixelFxDefinition(WaterOrb, "Water Orb", "Water", 2, 28f / 30, (float)WaterOrbEffect.Period,
                (WaterOrbEffect.Width, WaterOrbEffect.Height, WaterOrbEffect.OriginX, WaterOrbEffect.OriginY),
                WaterOrbEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = WaterOrbEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Waterfall, "Waterfall", "Water", 5, 19f / 30, (float)WaterfallEffect.Period,
                (WaterfallEffect.Width, WaterfallEffect.Height, WaterfallEffect.OriginX, WaterfallEffect.OriginY),
                WaterfallEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = WaterfallEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(WaveCrash, "Wave Crash", "Water", 6, 33f / 30, (float)WaveCrashEffect.Period,
                (WaveCrashEffect.Width, WaveCrashEffect.Height, WaveCrashEffect.OriginX, WaveCrashEffect.OriginY),
                WaveCrashEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = WaveCrashEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Whirlpool, "Whirlpool", "Water", 5, 21f / 30, (float)WhirlpoolEffect.Period,
                (WhirlpoolEffect.Width, WhirlpoolEffect.Height, WhirlpoolEffect.OriginX, WhirlpoolEffect.OriginY),
                WhirlpoolEffect.CreateRenderer,
                0x0a1630, 0x123063, 0x1b5596, 0x2a7fc4, 0x45a9e3, 0x86d3f5, 0xcdf1ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = WhirlpoolEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Aurora, "Aurora", "Weather", 3, 124f / 30, (float)AuroraEffect.Period,
                (AuroraEffect.Width, AuroraEffect.Height, AuroraEffect.OriginX, AuroraEffect.OriginY),
                AuroraEffect.CreateRenderer,
                0x081a1e, 0x0d3a36, 0x13664e, 0x1fa06a, 0x3fd88e, 0x9af7bf, 0xe6fff0, 0x120b2a, 0x26164f, 0x41208a, 0x6a34c0, 0x9c62e8, 0xd2b4ff, 0xf6eeff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = AuroraEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Blizzard, "Blizzard", "Weather", 9, 60f / 30, (float)BlizzardEffect.Period,
                (BlizzardEffect.Width, BlizzardEffect.Height, BlizzardEffect.OriginX, BlizzardEffect.OriginY),
                BlizzardEffect.CreateRenderer,
                0x0d111f, 0x182035, 0x27324d, 0x3e4d6e, 0x64779c, 0x9cb0d0, 0xd8e4f6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BlizzardEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CherryBlossoms, "Cherry Blossoms", "Weather", 12, 102f / 30, (float)CherryBlossomsEffect.Period,
                (CherryBlossomsEffect.Width, CherryBlossomsEffect.Height, CherryBlossomsEffect.OriginX, CherryBlossomsEffect.OriginY),
                CherryBlossomsEffect.CreateRenderer,
                0x4a1832, 0x8e3460, 0xd26a94, 0xf2a2c0, 0xffd2e2, 0xfff4f8)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CherryBlossomsEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Clouds, "Clouds", "Weather", 7, 144f / 30, (float)CloudsEffect.Period,
                (CloudsEffect.Width, CloudsEffect.Height, CloudsEffect.OriginX, CloudsEffect.OriginY),
                CloudsEffect.CreateRenderer,
                0x0c0c18, 0x16172a, 0x232540, 0x363a5a, 0x545a80, 0x8088ae, 0xbcc4e2, 0xf2f4ff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CloudsEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(FallingLeaves, "Falling Leaves", "Weather", 8, 113f / 30, (float)FallingLeavesEffect.Period,
                (FallingLeavesEffect.Width, FallingLeavesEffect.Height, FallingLeavesEffect.OriginX, FallingLeavesEffect.OriginY),
                FallingLeavesEffect.CreateRenderer,
                0x4a1d0c, 0x8a3a14, 0xc8621e, 0xf0982e, 0xffcf72, 0xfff0c4, 0x40101a, 0x7c1c22, 0xb8302a, 0xe85a3c, 0xff9a72, 0xffd8c4, 0x3e300c, 0x7a5c14, 0xb8901e, 0xe8c23a, 0xfff09a, 0xfffbe0)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FallingLeavesEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Fireflies, "Fireflies", "Weather", 2, 82f / 30, (float)FirefliesEffect.Period,
                (FirefliesEffect.Width, FirefliesEffect.Height, FirefliesEffect.OriginX, FirefliesEffect.OriginY),
                FirefliesEffect.CreateRenderer,
                0x2a3a10, 0x5a7a1a, 0x9ad02a, 0xd6ff5a, 0xf4ffb8, 0xffffff, 0x070f0b, 0x0c1a12, 0x13281a, 0x1d3a24, 0x2b5232, 0x3f6e40)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FirefliesEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Fog, "Fog", "Weather", 5, 90f / 30, (float)FogEffect.Period,
                (FogEffect.Width, FogEffect.Height, FogEffect.OriginX, FogEffect.OriginY),
                FogEffect.CreateRenderer,
                0x14121e, 0x24213a, 0x363250, 0x4f4a6c, 0x6d688b, 0x918cab, 0xbdb8d4, 0xece8f6)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FogEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(GodRays, "God Rays", "Weather", 3, 124f / 30, (float)GodRaysEffect.Period,
                (GodRaysEffect.Width, GodRaysEffect.Height, GodRaysEffect.OriginX, GodRaysEffect.OriginY),
                GodRaysEffect.CreateRenderer,
                0x1a1208, 0x3a2810, 0x7a5a24, 0xc89a44, 0xf2d27a, 0xfff2c4, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = GodRaysEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Rain, "Rain", "Weather", 4, 71f / 30, (float)RainEffect.Period,
                (RainEffect.Width, RainEffect.Height, RainEffect.OriginX, RainEffect.OriginY),
                RainEffect.CreateRenderer,
                0x0e1322, 0x1a2440, 0x283a5e, 0x3a5482, 0x5674a8, 0x84a6d6, 0xc0dcf8, 0xf2f8ff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = RainEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ShootingStars, "Shooting Stars", "Weather", 4, 165f / 30, (float)ShootingStarsEffect.Period,
                (ShootingStarsEffect.Width, ShootingStarsEffect.Height, ShootingStarsEffect.OriginX, ShootingStarsEffect.OriginY),
                ShootingStarsEffect.CreateRenderer,
                0x3a1e5a, 0x7a3a8a, 0xe0607a, 0xffa86a, 0xffe6a8, 0xffffff, 0x141428, 0x2a2a4a, 0x4c4c7c, 0x8e8ec4, 0xdcdcff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ShootingStarsEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Snow, "Snow", "Weather", 6, 117f / 30, (float)SnowEffect.Period,
                (SnowEffect.Width, SnowEffect.Height, SnowEffect.OriginX, SnowEffect.OriginY),
                SnowEffect.CreateRenderer,
                0x0c1020, 0x161d36, 0x24304f, 0x3a4a72, 0x5f74a3, 0x93abd6, 0xcfe0fa, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SnowEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Storm, "Storm", "Weather", 5, 90f / 30, (float)StormEffect.Period,
                (StormEffect.Width, StormEffect.Height, StormEffect.OriginX, StormEffect.OriginY),
                StormEffect.CreateRenderer,
                0x09080f, 0x121120, 0x1b1a30, 0x262541, 0x363a5c, 0x4f5d8c, 0x7790c6, 0xc2d6ff, 0x2a1a6e, 0x4835c2, 0x6a6cff, 0x78b8ff, 0xc6ebff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = StormEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ArcaneBeam, "Arcane Beam", "Arcane", 10, 16f / 30, (float)ArcaneBeamEffect.Period,
                (ArcaneBeamEffect.Width, ArcaneBeamEffect.Height, ArcaneBeamEffect.OriginX, ArcaneBeamEffect.OriginY),
                ArcaneBeamEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ArcaneBeamEffect.CreateLayerRenderer,
                KeepUpright = false,
            },
            new PixelFxDefinition(ArcaneMissiles, "Arcane Missiles", "Arcane", 3, 29f / 30, (float)ArcaneMissilesEffect.Period,
                (ArcaneMissilesEffect.Width, ArcaneMissilesEffect.Height, ArcaneMissilesEffect.OriginX, ArcaneMissilesEffect.OriginY),
                ArcaneMissilesEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ArcaneMissilesEffect.CreateLayerRenderer,
                KeepUpright = false,
            },
            new PixelFxDefinition(ArcaneOrb, "Arcane Orb", "Arcane", 6, 17f / 30, (float)ArcaneOrbEffect.Period,
                (ArcaneOrbEffect.Width, ArcaneOrbEffect.Height, ArcaneOrbEffect.OriginX, ArcaneOrbEffect.OriginY),
                ArcaneOrbEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ArcaneOrbEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(BlinkIn, "Blink In", "Arcane", 12, 15f / 30, (float)BlinkInEffect.Period,
                (BlinkInEffect.Width, BlinkInEffect.Height, BlinkInEffect.OriginX, BlinkInEffect.OriginY),
                BlinkInEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BlinkInEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(BlinkOut, "Blink Out", "Arcane", 11, 16f / 30, (float)BlinkOutEffect.Period,
                (BlinkOutEffect.Width, BlinkOutEffect.Height, BlinkOutEffect.OriginX, BlinkOutEffect.OriginY),
                BlinkOutEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BlinkOutEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                ActorReplacement = ActorReplacementMode.WithEffect,
                KeepUpright = true,
            },
            new PixelFxDefinition(ManaBurst, "Mana Burst", "Arcane", 9, 14f / 30, (float)ManaBurstEffect.Period,
                (ManaBurstEffect.Width, ManaBurstEffect.Height, ManaBurstEffect.OriginX, ManaBurstEffect.OriginY),
                ManaBurstEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ManaBurstEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Portal, "Portal", "Arcane", 4, 26f / 30, (float)PortalEffect.Period,
                (PortalEffect.Width, PortalEffect.Height, PortalEffect.OriginX, PortalEffect.OriginY),
                PortalEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = PortalEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(RuneCircle, "Rune Circle", "Arcane", 8, 27f / 30, (float)RuneCircleEffect.Period,
                (RuneCircleEffect.Width, RuneCircleEffect.Height, RuneCircleEffect.OriginX, RuneCircleEffect.OriginY),
                RuneCircleEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = RuneCircleEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(StarFall, "Star Fall", "Arcane", 13, 25f / 30, (float)StarFallEffect.Period,
                (StarFallEffect.Width, StarFallEffect.Height, StarFallEffect.OriginX, StarFallEffect.OriginY),
                StarFallEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = StarFallEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(TimeStop, "Time Stop", "Arcane", 14, 35f / 30, (float)TimeStopEffect.Period,
                (TimeStopEffect.Width, TimeStopEffect.Height, TimeStopEffect.OriginX, TimeStopEffect.OriginY),
                TimeStopEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = TimeStopEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Bat, "Bat", "Critters", 1, 8f / 30, (float)BatEffect.Period,
                (BatEffect.Width, BatEffect.Height, BatEffect.OriginX, BatEffect.OriginY),
                BatEffect.CreateRenderer,
                0x0c0912, 0x1f1629, 0x382645, 0x5b3f66, 0x866089, 0xb88fb0, 0xe8cfe0, 0x8a1020, 0xff3b30, 0xffb04a, 0xfff0c0)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = BatEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Bird, "Bird", "Critters", 1, 5f / 30, (float)BirdEffect.Period,
                (BirdEffect.Width, BirdEffect.Height, BirdEffect.OriginX, BirdEffect.OriginY),
                BirdEffect.CreateRenderer,
                0x0a0e1e, 0x18244a, 0x24407a, 0x3466aa, 0x5a94d4, 0x9cc8f0, 0xeaf6ff, 0x4a1a0e, 0xa8441c, 0xe8783a, 0xffb070)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = BirdEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Butterfly, "Butterfly", "Critters", 1, 35f / 30, (float)ButterflyEffect.Period,
                (ButterflyEffect.Width, ButterflyEffect.Height, ButterflyEffect.OriginX, ButterflyEffect.OriginY),
                ButterflyEffect.CreateRenderer,
                0x0b0f24, 0x16224f, 0x1f3f8a, 0x2f74c8, 0x4fb4f0, 0xa0e6ff, 0xffffff, 0x3a1a08, 0xc8641a, 0xffb43c, 0xfff0b0)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = ButterflyEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Eyeball, "Eyeball", "Critters", 1, 23f / 30, (float)EyeballEffect.Period,
                (EyeballEffect.Width, EyeballEffect.Height, EyeballEffect.OriginX, EyeballEffect.OriginY),
                EyeballEffect.CreateRenderer,
                0x2a1420, 0x6a3040, 0xb07078, 0xdcbcb4, 0xf4e9de, 0xffffff, 0x1e0c16, 0x4a1a2c, 0x7c2c40, 0xb04a58, 0xe07a80, 0x0c2a14, 0x1f6a2a, 0x3fae3a, 0x9be05a, 0xe8ffb0)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = EyeballEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(FishSchool, "Fish School", "Critters", 1, 126f / 30, (float)FishSchoolEffect.Period,
                (FishSchoolEffect.Width, FishSchoolEffect.Height, FishSchoolEffect.OriginX, FishSchoolEffect.OriginY),
                FishSchoolEffect.CreateRenderer,
                0x0a1a2a, 0x123552, 0x1d5a7e, 0x2f8aa8, 0x62bccc, 0xbfe8e6, 0xf4fff8, 0x5a1e14, 0xd8582a, 0xffa04a)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = FishSchoolEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(FlyingSkull, "Flying Skull", "Critters", 1, 64f / 30, (float)FlyingSkullEffect.Period,
                (FlyingSkullEffect.Width, FlyingSkullEffect.Height, FlyingSkullEffect.OriginX, FlyingSkullEffect.OriginY),
                FlyingSkullEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff, 0x1a1114, 0x3e2b2a, 0x6b5144, 0x9e8467, 0xcdb892, 0xefe2bf, 0xfffaea)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FlyingSkullEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Frog, "Frog", "Critters", 1, 42f / 30, (float)FrogEffect.Period,
                (FrogEffect.Width, FrogEffect.Height, FrogEffect.OriginX, FrogEffect.OriginY),
                FrogEffect.CreateRenderer,
                0x0a160c, 0x173a18, 0x256024, 0x3a8a2e, 0x62b440, 0xa8e070, 0xe8ffc0, 0x5e5a24, 0xbdb45a, 0xefe9a8)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FrogEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Ghost, "Ghost", "Critters", 1, 25f / 30, (float)GhostEffect.Period,
                (GhostEffect.Width, GhostEffect.Height, GhostEffect.OriginX, GhostEffect.OriginY),
                GhostEffect.CreateRenderer,
                0x10142a, 0x232c52, 0x3e4f86, 0x6b84bb, 0xa3b8e2, 0xd8e4ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = GhostEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Jellyfish, "Jellyfish", "Critters", 1, 10f / 30, (float)JellyfishEffect.Period,
                (JellyfishEffect.Width, JellyfishEffect.Height, JellyfishEffect.OriginX, JellyfishEffect.OriginY),
                JellyfishEffect.CreateRenderer,
                0x140b2b, 0x2a1650, 0x4b2386, 0x7a3cb8, 0xb066e0, 0xe09cf5, 0xffd6ff, 0xffffff, 0x0b3550, 0x1f7fa8, 0x4fd2e8, 0xb8fbff)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = JellyfishEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Slime, "Slime", "Critters", 1, 35f / 30, (float)SlimeEffect.Period,
                (SlimeEffect.Width, SlimeEffect.Height, SlimeEffect.OriginX, SlimeEffect.OriginY),
                SlimeEffect.CreateRenderer,
                0x061412, 0x0b2f2b, 0x12594a, 0x1f8f4f, 0x47c752, 0xa6f06a, 0xf0ffd2)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SlimeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Snake, "Snake", "Critters", 1, 12f / 30, (float)SnakeEffect.Period,
                (SnakeEffect.Width, SnakeEffect.Height, SnakeEffect.OriginX, SnakeEffect.OriginY),
                SnakeEffect.CreateRenderer,
                0x081410, 0x123a1e, 0x1d5e2a, 0x2f8a36, 0x5cb848, 0xa8e070, 0xe8ffc0, 0x4a3a14, 0xb08a34, 0xf0d878)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SnakeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Wisp, "Wisp", "Critters", 1, 16f / 30, (float)WispEffect.Period,
                (WispEffect.Width, WispEffect.Height, WispEffect.OriginX, WispEffect.OriginY),
                WispEffect.CreateRenderer,
                0x0a1f2e, 0x0f3d52, 0x14707e, 0x1fa8a8, 0x4fe0c8, 0xa8fff0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = WispEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(AcidSplash, "Acid Splash", "Nature", 6, 11f / 30, (float)AcidSplashEffect.Period,
                (AcidSplashEffect.Width, AcidSplashEffect.Height, AcidSplashEffect.OriginX, AcidSplashEffect.OriginY),
                AcidSplashEffect.CreateRenderer,
                0x0e140a, 0x1c3010, 0x2c5214, 0x457e18, 0x6aae1c, 0xa0dc2a, 0xdcff6a, 0xf8ffd0)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = AcidSplashEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Boulder, "Boulder", "Nature", 11, 17f / 30, (float)BoulderEffect.Period,
                (BoulderEffect.Width, BoulderEffect.Height, BoulderEffect.OriginX, BoulderEffect.OriginY),
                BoulderEffect.CreateRenderer,
                0x100e12, 0x1e1a22, 0x302a36, 0x463e4c, 0x5e5464, 0x7c7080, 0xa0949e, 0xcec4c8, 0xfff3a6, 0xffe26b, 0xff8a2a, 0xf2561d)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BoulderEffect.CreateLayerRenderer,
                KeepUpright = false,
            },
            new PixelFxDefinition(EarthSpike, "Earth Spike", "Nature", 5, 15f / 30, (float)EarthSpikeEffect.Period,
                (EarthSpikeEffect.Width, EarthSpikeEffect.Height, EarthSpikeEffect.OriginX, EarthSpikeEffect.OriginY),
                EarthSpikeEffect.CreateRenderer,
                0x120c0c, 0x251917, 0x3b2a24, 0x553d31, 0x715440, 0x8f6e52, 0xb8966e, 0xe6d0a8)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = EarthSpikeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(HealingBloom, "Healing Bloom", "Nature", 4, 36f / 30, (float)HealingBloomEffect.Period,
                (HealingBloomEffect.Width, HealingBloomEffect.Height, HealingBloomEffect.OriginX, HealingBloomEffect.OriginY),
                HealingBloomEffect.CreateRenderer,
                0x0c1a10, 0x173a1a, 0x24582a, 0x357a34, 0x52a03e, 0x86c84e, 0xc4ec7a, 0xf4ffd0, 0x4a1a3a, 0xa8406e, 0xec8ab0, 0xffd8e8, 0xa8641a, 0xf0b42e, 0xffe680, 0xfffbe0)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HealingBloomEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(LeafStorm, "Leaf Storm", "Nature", 5, 22f / 30, (float)LeafStormEffect.Period,
                (LeafStormEffect.Width, LeafStormEffect.Height, LeafStormEffect.OriginX, LeafStormEffect.OriginY),
                LeafStormEffect.CreateRenderer,
                0x1a2420, 0x2e4038, 0x4a6656, 0x7a9a84, 0xb4d0b8, 0xeef8e8, 0x123818, 0x2f7a2a, 0x6cb83a, 0xc8f070, 0x4a2a08, 0xa8701c, 0xe8b42e, 0xfff09a, 0x3a1010, 0x9a2e1c, 0xe0642a, 0xffb070)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = LeafStormEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(PoisonCloud, "Poison Cloud", "Nature", 3, 45f / 30, (float)PoisonCloudEffect.Period,
                (PoisonCloudEffect.Width, PoisonCloudEffect.Height, PoisonCloudEffect.OriginX, PoisonCloudEffect.OriginY),
                PoisonCloudEffect.CreateRenderer,
                0x0e0816, 0x24123a, 0x3e2056, 0x5a3a62, 0x6a6a3a, 0x96aa30, 0xcce040, 0xf4ffa0)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = PoisonCloudEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Quake, "Quake", "Nature", 12, 31f / 30, (float)QuakeEffect.Period,
                (QuakeEffect.Width, QuakeEffect.Height, QuakeEffect.OriginX, QuakeEffect.OriginY),
                QuakeEffect.CreateRenderer,
                0x0e0c14, 0x1a1724, 0x211d2d, 0x2b2639, 0x3a3450, 0x4a4263, 0x6a6088, 0x8e86a8, 0x4a1a0c, 0xa8401a, 0xff8a2a, 0xffd27a, 0xfff4d0)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = QuakeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(RootSnare, "Root Snare", "Nature", 7, 33f / 30, (float)RootSnareEffect.Period,
                (RootSnareEffect.Width, RootSnareEffect.Height, RootSnareEffect.OriginX, RootSnareEffect.OriginY),
                RootSnareEffect.CreateRenderer,
                0x140c08, 0x2a1a10, 0x46301e, 0x64462a, 0x86623a, 0xa8824e, 0xccaa70, 0xecd6a0, 0x123818, 0x2f7a2a, 0x6cb83a, 0xc8f070)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = RootSnareEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(SporeBurst, "Spore Burst", "Nature", 9, 34f / 30, (float)SporeBurstEffect.Period,
                (SporeBurstEffect.Width, SporeBurstEffect.Height, SporeBurstEffect.OriginX, SporeBurstEffect.OriginY),
                SporeBurstEffect.CreateRenderer,
                0x06141c, 0x0c2a34, 0x11484e, 0x17706a, 0x22a08a, 0x4cd0a8, 0xa8f4d0, 0xf0fff6, 0x1a0c1e, 0x3a1438, 0x62204e, 0x8e3462, 0xbc5276, 0xe88a96, 0x2a2230, 0x5a4e5e, 0x9a8e98, 0xd8ccd0, 0xf6eeee)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = SporeBurstEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Thorns, "Thorns", "Nature", 8, 23f / 30, (float)ThornsEffect.Period,
                (ThornsEffect.Width, ThornsEffect.Height, ThornsEffect.OriginX, ThornsEffect.OriginY),
                ThornsEffect.CreateRenderer,
                0x160c0e, 0x2e1418, 0x4e2224, 0x743a30, 0x9a5a3e, 0xc08458, 0xe2b484, 0xfbe8c8, 0x123818, 0x2f7a2a, 0x6cb83a, 0xc8f070, 0x120c0c, 0x251917, 0x3b2a24, 0x553d31, 0x715440, 0x8f6e52, 0xb8966e, 0xe6d0a8)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ThornsEffect.CreateLayerRenderer,
                KeepUpright = false,
            },
            new PixelFxDefinition(Tornado, "Tornado", "Nature", 4, 37f / 30, (float)TornadoEffect.Period,
                (TornadoEffect.Width, TornadoEffect.Height, TornadoEffect.OriginX, TornadoEffect.OriginY),
                TornadoEffect.CreateRenderer,
                0x141221, 0x231f33, 0x36314a, 0x4d4762, 0x68617d, 0x8a839e, 0xb3adc4, 0xe2def0, 0x2a2018, 0x4e3e2e, 0x76624a, 0xa08a6a, 0xcbb894, 0x4a200c, 0xa8541c, 0xe8962e, 0xffd27a, 0x123818, 0x2f7a2a, 0x6cb83a, 0xc8f070)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = TornadoEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ToxicPuddle, "Toxic Puddle", "Nature", 2, 45f / 30, (float)ToxicPuddleEffect.Period,
                (ToxicPuddleEffect.Width, ToxicPuddleEffect.Height, ToxicPuddleEffect.OriginX, ToxicPuddleEffect.OriginY),
                ToxicPuddleEffect.CreateRenderer,
                0x06070a, 0x0c100c, 0x141a10, 0x1e2814, 0x2e3c18, 0x5a7a1c, 0xa6d42a, 0xecff86, 0x2a1648, 0x5a2e8e, 0x1e7a86, 0x6adccc)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ToxicPuddleEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(VineWhip, "Vine Whip", "Nature", 3, 16f / 30, (float)VineWhipEffect.Period,
                (VineWhipEffect.Width, VineWhipEffect.Height, VineWhipEffect.OriginX, VineWhipEffect.OriginY),
                VineWhipEffect.CreateRenderer,
                0x0c1a10, 0x173a1a, 0x24582a, 0x357a34, 0x52a03e, 0x86c84e, 0xc4ec7a, 0xf4ffd0, 0x2a1410, 0x5e2a1a, 0xa04c2e, 0xe89a6a, 0x120c0c, 0x251917, 0x3b2a24, 0x553d31, 0x715440, 0x8f6e52, 0xb8966e, 0xe6d0a8)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = VineWhipEffect.CreateLayerRenderer,
                KeepUpright = false,
            },
            new PixelFxDefinition(ChestOpen, "Chest Open", "Pickups", 3, 34f / 30, (float)ChestOpenEffect.Period,
                (ChestOpenEffect.Width, ChestOpenEffect.Height, ChestOpenEffect.OriginX, ChestOpenEffect.OriginY),
                ChestOpenEffect.CreateRenderer,
                0x1e1206, 0x4a2c08, 0x86520c, 0xc48412, 0xf0b424, 0xffe066, 0xfff6c4, 0xffffff, 0x110a10, 0x24131a, 0x3a1f1f, 0x552d24, 0x73402c, 0x925737, 0xb07246)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ChestOpenEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CoinSpin, "Coin Spin", "Pickups", 3, 21f / 30, (float)CoinSpinEffect.Period,
                (CoinSpinEffect.Width, CoinSpinEffect.Height, CoinSpinEffect.OriginX, CoinSpinEffect.OriginY),
                CoinSpinEffect.CreateRenderer,
                0x1e1206, 0x4a2c08, 0x86520c, 0xc48412, 0xf0b424, 0xffe066, 0xfff6c4, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CoinSpinEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CollectBurst, "Collect Burst", "Pickups", 3, 4f / 30, (float)CollectBurstEffect.Period,
                (CollectBurstEffect.Width, CollectBurstEffect.Height, CollectBurstEffect.OriginX, CollectBurstEffect.OriginY),
                CollectBurstEffect.CreateRenderer,
                0x1a0516, 0x3d0a33, 0x701560, 0xb0228f, 0xf53cd1, 0xff86e6, 0xffd2f6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CollectBurstEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(CrystalShard, "Crystal Shard", "Pickups", 8, 38f / 30, (float)CrystalShardEffect.Period,
                (CrystalShardEffect.Width, CrystalShardEffect.Height, CrystalShardEffect.OriginX, CrystalShardEffect.OriginY),
                CrystalShardEffect.CreateRenderer,
                0x1a0a04, 0x3e1606, 0x702a08, 0xa8480c, 0xe07818, 0xffa838, 0xffd890, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = CrystalShardEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(GemSpin, "Gem Spin", "Pickups", 6, 18f / 30, (float)GemSpinEffect.Period,
                (GemSpinEffect.Width, GemSpinEffect.Height, GemSpinEffect.OriginX, GemSpinEffect.OriginY),
                GemSpinEffect.CreateRenderer,
                0x16040e, 0x3e0a1e, 0x760e2e, 0xb8163c, 0xec3250, 0xff7482, 0xffc4c8, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = GemSpinEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(HeartPickup, "Heart Pickup", "Pickups", 4, 6f / 30, (float)HeartPickupEffect.Period,
                (HeartPickupEffect.Width, HeartPickupEffect.Height, HeartPickupEffect.OriginX, HeartPickupEffect.OriginY),
                HeartPickupEffect.CreateRenderer,
                0x1a0408, 0x4a0a14, 0x8a1222, 0xd02436, 0xff4a56, 0xff8a8e, 0xffd0cc, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HeartPickupEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(KeyGlint, "Key Glint", "Pickups", 7, 31f / 30, (float)KeyGlintEffect.Period,
                (KeyGlintEffect.Width, KeyGlintEffect.Height, KeyGlintEffect.OriginX, KeyGlintEffect.OriginY),
                KeyGlintEffect.CreateRenderer,
                0x0e1018, 0x222838, 0x3c4660, 0x5e6d8e, 0x8c9cbc, 0xbccae2, 0xe6eeff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = KeyGlintEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(LootBeam, "Loot Beam", "Pickups", 4, 34f / 30, (float)LootBeamEffect.Period,
                (LootBeamEffect.Width, LootBeamEffect.Height, LootBeamEffect.OriginX, LootBeamEffect.OriginY),
                LootBeamEffect.CreateRenderer,
                0x140a24, 0x2c1250, 0x4b1d86, 0x7330c0, 0xa050f0, 0xc890ff, 0xecd4ff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = LootBeamEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Potion, "Potion", "Pickups", 5, 24f / 30, (float)PotionEffect.Period,
                (PotionEffect.Width, PotionEffect.Height, PotionEffect.OriginX, PotionEffect.OriginY),
                PotionEffect.CreateRenderer,
                0x1a0516, 0x3d0a33, 0x701560, 0xb0228f, 0xf53cd1, 0xff86e6, 0xffd2f6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = PotionEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(PowerStar, "Power Star", "Pickups", 9, 14f / 30, (float)PowerStarEffect.Period,
                (PowerStarEffect.Width, PowerStarEffect.Height, PowerStarEffect.OriginX, PowerStarEffect.OriginY),
                PowerStarEffect.CreateRenderer,
                0x2a1604, 0x5e3208, 0xa05c0c, 0xe09414, 0xffc626, 0xffe866, 0xfff8c4, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = PowerStarEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(XpOrb, "XP Orb", "Pickups", 2, 7f / 30, (float)XpOrbEffect.Period,
                (XpOrbEffect.Width, XpOrbEffect.Height, XpOrbEffect.OriginX, XpOrbEffect.OriginY),
                XpOrbEffect.CreateRenderer,
                0x0c1806, 0x1e3a0a, 0x36620e, 0x5c9614, 0x8cd024, 0xc4f060, 0xeffcc0, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = XpOrbEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ArrowShot, "Arrow Shot", "Moves", 1, 20f / 30, ArrowShotTimeline.Tail,
                (ArrowShotEffect.Width, ArrowShotEffect.Height, ArrowShotEffect.OriginX, ArrowShotEffect.OriginY),
                ArrowShotEffect.CreateRenderer, 0x7a1f2c, 0xb8323c, 0xe8e2d6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(DashStrike, "Dash Strike", "Moves", 1, 8f / 30, DashStrikeEffect.Duration,
                (DashStrikeEffect.Width, DashStrikeEffect.Height, DashStrikeEffect.OriginX, DashStrikeEffect.OriginY),
                DashStrikeEffect.CreateRenderer,
                0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xb8c9e8, 0xe8f1ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
            },
            new PixelFxDefinition(EarthStomp, "Earth Stomp", "Moves", 1, 17f / 30, EarthStompEffect.Duration,
                (EarthStompEffect.Width, EarthStompEffect.Height, EarthStompEffect.OriginX, EarthStompEffect.OriginY),
                EarthStompEffect.CreateRenderer, 0x120c0c, 0x251917, 0x3b2a24, 0x553d31, 0x715440, 0x8f6e52, 0xb8966e, 0xe6d0a8)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = EarthStompEffect.CreateLayerRenderer,
                TargetFootX = EarthStompEffect.TargetX,
            },
            new PixelFxDefinition(GroundPound, "Ground Pound", "Moves", 1, 24f / 30, GroundPoundEffect.Duration,
                (GroundPoundEffect.Width, GroundPoundEffect.Height, GroundPoundEffect.OriginX, GroundPoundEffect.OriginY),
                GroundPoundEffect.CreateRenderer,
                0x2a1712, 0x5e2c1c, 0xa4502a, 0xe8893a, 0xffc764, 0xfff0b4, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = GroundPoundEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(HolySmite, "Holy Smite", "Moves", 1, 20f / 30, HolySmiteEffect.Duration,
                (HolySmiteEffect.Width, HolySmiteEffect.Height, HolySmiteEffect.OriginX, HolySmiteEffect.OriginY),
                HolySmiteEffect.CreateRenderer,
                0x3b1d2a, 0x7a3a2c, 0xc4652e, 0xf0a040, 0xffd25e, 0xfff0a0, 0xfffbe0, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = HolySmiteEffect.CreateLayerRenderer,
                TargetFootX = HolySmiteEffect.TargetX,
            },
            new PixelFxDefinition(IceLanceThrow, "Ice Lance Throw", "Moves", 1, 30f / 30, SnowflakeBurstEffect.Duration,
                (IceLanceThrowEffect.Width, IceLanceThrowEffect.Height, IceLanceThrowEffect.OriginX, IceLanceThrowEffect.OriginY),
                IceLanceThrowEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff),
            new PixelFxDefinition(LightningCall, "Lightning Call", "Moves", 1, 24f / 30, LightningCallEffect.Duration,
                (LightningCallEffect.Width, LightningCallEffect.Height, LightningCallEffect.OriginX, LightningCallEffect.OriginY),
                LightningCallEffect.CreateRenderer, LightningBolt.Volt)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = LightningCallEffect.CreateLayerRenderer,
                TargetFootX = LightningCallEffect.TargetX,
            },
            new PixelFxDefinition(MeteorCall, "Meteor Call", "Moves", 1, 53f / 30, MeteorCallEffect.Duration,
                (MeteorCallEffect.Width, MeteorCallEffect.Height, MeteorCallEffect.OriginX, MeteorCallEffect.OriginY),
                MeteorCallEffect.CreateRenderer,
                0x140a26, 0x2b1252, 0x481c88, 0x6b2cc0, 0x9a48ec, 0xc684ff, 0xecc8ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = MeteorCallEffect.CreateLayerRenderer,
                TargetFootX = MeteorCallEffect.TargetX,
            },
            new PixelFxDefinition(PistolShots, "Pistol Shots", "Moves", 1, 14f / 30, PistolShotsEffect.Duration,
                (PistolShotsEffect.Width, PistolShotsEffect.Height, PistolShotsEffect.OriginX, PistolShotsEffect.OriginY),
                PistolShotsEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(RocketLauncher, "Rocket Launcher", "Moves", 1, 31f / 30, RocketLauncherEffect.Duration,
                (RocketLauncherEffect.Width, RocketLauncherEffect.Height, RocketLauncherEffect.OriginX, RocketLauncherEffect.OriginY),
                RocketLauncherEffect.CreateRenderer,
                0x4a1712, 0x8a1f17, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = RocketLauncherEffect.CreateLayerRenderer,
                TargetFootX = RocketLauncherEffect.TargetX,
            },
            new PixelFxDefinition(SwordCombo, "Sword Combo", "Moves", 1, 42f / 30, SwordComboEffect.Duration,
                (SwordComboEffect.Width, SwordComboEffect.Height, SwordComboEffect.OriginX, SwordComboEffect.OriginY),
                SwordComboEffect.CreateRenderer,
                0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xb8c9e8, 0xe8f1ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = SwordComboEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(FireballThrow, "Fireball Throw", "Moves", 1, 1.57f, SmallExplosionEffect.Duration,
                (FireballThrowEffect.Width, FireballThrowEffect.Height, FireballThrowEffect.OriginX, FireballThrowEffect.OriginY),
                FireballThrowEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffc23d, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Cast,
                CreateLayerRenderer = FireballThrowEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(Shuriken, "Shuriken", "Projectile", 17, 0.43f, (float)ShurikenEffect.Duration,
                (ShurikenEffect.Width, ShurikenEffect.Height, ShurikenEffect.OriginX, ShurikenEffect.OriginY),
                ShurikenEffect.CreateRenderer,
                0x163341, 0x28788a, 0x46c7d4, 0xbdfcff),
            new PixelFxDefinition(HitSpark, "Hit Spark", "Impacts", 4, 1f / 30, HitSparkEffect.Duration,
                (HitSparkEffect.Width, HitSparkEffect.Height, HitSparkEffect.OriginX, HitSparkEffect.OriginY),
                HitSparkEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffe26b, 0xfff3a6, 0xffffff),
            new PixelFxDefinition(HitFlash, "Hit Flash", "Impacts", 17, 2f / 30, HitFlashEffect.Duration,
                (HitFlashEffect.Width, HitFlashEffect.Height, HitFlashEffect.OriginX, HitFlashEffect.OriginY),
                HitFlashEffect.CreateRenderer,
                0x14040a, 0x3a0a14, 0x6a101c, 0xa01824, 0xd42a30, 0xff5a50, 0xff9a8a),
            new PixelFxDefinition(Parry, "Parry", "Impacts", 11, 2f / 30, ParryEffect.Duration,
                (ParryEffect.Width, ParryEffect.Height, ParryEffect.OriginX, ParryEffect.OriginY),
                ParryEffect.CreateRenderer,
                0x2a1a08, 0x6a4410, 0xb07a1a, 0xe8b030, 0xffe066, 0xfff6c4, 0xffffff),
            new PixelFxDefinition(ImpactFrame, "Impact Frame", "Impacts", 19, 2f / 30, ImpactFrameEffect.Duration,
                (ImpactFrameEffect.Width, ImpactFrameEffect.Height, ImpactFrameEffect.OriginX, ImpactFrameEffect.OriginY),
                ImpactFrameEffect.CreateRenderer, 0x000000, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Middle,
                KeepUpright = true,
            },
            new PixelFxDefinition(HeavyLanding, "Heavy Landing", "Impacts", 14, 6f / 30, HeavyLandingEffect.Duration,
                (HeavyLandingEffect.Width, HeavyLandingEffect.Height, HeavyLandingEffect.OriginX, HeavyLandingEffect.OriginY),
                HeavyLandingEffect.CreateRenderer,
                0x1c1a24, 0x2f2a3a, 0x4a4258, 0x6b6280, 0x9088a4, 0xbdb6cc, 0xe6e1ee)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = HeavyLandingEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(BallLightning, "Ball Lightning", "Lightning", 9, 62f / 30, BallLightningEffect.Duration,
                (BallLightningEffect.Width, BallLightningEffect.Height, BallLightningEffect.OriginX, BallLightningEffect.OriginY),
                BallLightningEffect.CreateRenderer, LightningBolt.Volt)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(ZapHit, "Zap Hit", "Lightning", 3, 3f / 30, ZapHitEffect.Duration,
                (ZapHitEffect.Width, ZapHitEffect.Height, ZapHitEffect.OriginX, ZapHitEffect.OriginY),
                ZapHitEffect.CreateRenderer, LightningBolt.Volt)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Middle,
                CreateLayerRenderer = ZapHitEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(Thunderclap, "Thunderclap", "Lightning", 6, 6f / 30, ThunderclapEffect.Duration,
                (ThunderclapEffect.Width, ThunderclapEffect.Height, ThunderclapEffect.OriginX, ThunderclapEffect.OriginY),
                ThunderclapEffect.CreateRenderer, LightningBolt.Volt)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ThunderclapEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(TeslaCoil, "Tesla Coil", "Lightning", 4, 14f / 30, TeslaCoilEffect.Duration,
                (TeslaCoilEffect.Width, TeslaCoilEffect.Height, TeslaCoilEffect.OriginX, TeslaCoilEffect.OriginY),
                TeslaCoilEffect.CreateRenderer, LightningBolt.Volt)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(StormCloud, "Storm Cloud", "Lightning", 8, 52f / 30, StormCloudEffect.Duration,
                (StormCloudEffect.Width, StormCloudEffect.Height, StormCloudEffect.OriginX, StormCloudEffect.OriginY),
                StormCloudEffect.CreateRenderer, LightningBolt.Volt)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(SparkArc, "Spark Arc", "Lightning", 2, 35f / 30, SparkArcEffect.Duration,
                (SparkArcEffect.Width, SparkArcEffect.Height, SparkArcEffect.OriginX, SparkArcEffect.OriginY),
                SparkArcEffect.CreateRenderer, LightningBolt.Volt)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(PlasmaBall, "Plasma Ball", "Lightning", 6, 19f / 30, PlasmaBallEffect.Duration,
                (PlasmaBallEffect.Width, PlasmaBallEffect.Height, PlasmaBallEffect.OriginX, PlasmaBallEffect.OriginY),
                PlasmaBallEffect.CreateRenderer, 0x1a0828, 0x3b0f5e, 0x6a1d9c, 0xa03ad6, 0xd46cf2, 0xf2a8ff, 0xffe2ff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(LightningStrike, "Lightning Strike", "Lightning", 5, 23f / 30, LightningStrikeEffect.Duration,
                (LightningStrikeEffect.Width, LightningStrikeEffect.Height, LightningStrikeEffect.OriginX, LightningStrikeEffect.OriginY),
                LightningStrikeEffect.CreateRenderer, LightningBolt.Volt)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = LightningStrikeEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Electrified, "Electrified", "Lightning", 5, 4f / 30, ElectrifiedEffect.Duration,
                (ElectrifiedEffect.Width, ElectrifiedEffect.Height, ElectrifiedEffect.OriginX, ElectrifiedEffect.OriginY),
                ElectrifiedEffect.CreateRenderer, LightningBolt.Volt)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ElectrifiedEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                UsesBackActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(ChargeUp, "Charge Up", "Lightning", 4, 50f / 30, ChargeUpEffect.Duration,
                (ChargeUpEffect.Width, ChargeUpEffect.Height, ChargeUpEffect.OriginX, ChargeUpEffect.OriginY),
                ChargeUpEffect.CreateRenderer, LightningBolt.Volt)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ChargeUpEffect.CreateLayerRenderer,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(ChainLightning, "Chain Lightning", "Lightning", 3, 11f / 30, ChainLightningEffect.Duration,
                (ChainLightningEffect.Width, ChainLightningEffect.Height, ChainLightningEffect.OriginX, ChainLightningEffect.OriginY),
                ChainLightningEffect.CreateRenderer, LightningBolt.Volt)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ChainLightningEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(ShieldBlock, "Shield Block", "Impacts", 12, 3f / 30, ShieldBlockEffect.Duration,
                (ShieldBlockEffect.Width, ShieldBlockEffect.Height, ShieldBlockEffect.OriginX, ShieldBlockEffect.OriginY),
                ShieldBlockEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = ShieldBlockEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(Ricochet, "Ricochet", "Impacts", 8, 3f / 30, RicochetEffect.Duration,
                (RicochetEffect.Width, RicochetEffect.Height, RicochetEffect.OriginX, RicochetEffect.OriginY),
                RicochetEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = RicochetEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(BulletImpact, "Bullet Impact", "Impacts", 6, 1f / 30, BulletImpactEffect.Duration,
                (BulletImpactEffect.Width, BulletImpactEffect.Height, BulletImpactEffect.OriginX, BulletImpactEffect.OriginY),
                BulletImpactEffect.CreateRenderer,
                0x4a1712, 0xc9281f, 0xf2561d, 0xff8a2a, 0xffe26b, 0xfff3a6, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BulletImpactEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(BluntHit, "Blunt Hit", "Impacts", 9, 1f / 30, BluntHitEffect.Duration,
                (BluntHitEffect.Width, BluntHitEffect.Height, BluntHitEffect.OriginX, BluntHitEffect.OriginY),
                BluntHitEffect.CreateRenderer,
                0x1d1620, 0x4a3a3c, 0x7d6a66, 0xb09c90, 0xdccab4, 0xf6ead2, 0xffffff),
            new PixelFxDefinition(CriticalHit, "Critical Hit", "Impacts", 3, 2f / 30, CriticalHitEffect.Duration,
                (CriticalHitEffect.Width, CriticalHitEffect.Height, CriticalHitEffect.OriginX, CriticalHitEffect.OriginY),
                CriticalHitEffect.CreateRenderer,
                0x2a0510, 0x5c0a1c, 0xa3142a, 0xe0302c, 0xff7a2a, 0xffc23d, 0xfff09a, 0xffffff),
            new PixelFxDefinition(Freeze, "Freeze", "Ice", 5, 36f / 30, FreezeEffect.Duration,
                (FreezeEffect.Width, FreezeEffect.Height, FreezeEffect.OriginX, FreezeEffect.OriginY),
                FreezeEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FreezeEffect.CreateLayerRenderer,
                UsesBackActorMask = true,
                UsesProjectedActorMask = true,
                KeepUpright = true,
            },
            new PixelFxDefinition(BlizzardVortex, "Blizzard Vortex", "Ice", 17, 15f / 30, BlizzardVortexEffect.Duration,
                (BlizzardVortexEffect.Width, BlizzardVortexEffect.Height, BlizzardVortexEffect.OriginX, BlizzardVortexEffect.OriginY),
                BlizzardVortexEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = BlizzardVortexEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(FrostBreath, "Frost Breath", "Ice", 11, 10f / 30, FrostBreathEffect.Duration,
                (FrostBreathEffect.Width, FrostBreathEffect.Height, FrostBreathEffect.OriginX, FrostBreathEffect.OriginY),
                FrostBreathEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                CreateLayerRenderer = FrostBreathEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(IceLance, "Ice Lance", "Ice", 13, 7f / 30, IceLanceEffect.Duration,
                (IceLanceEffect.Width, IceLanceEffect.Height, IceLanceEffect.OriginX, IceLanceEffect.OriginY),
                IceLanceEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff),
            new PixelFxDefinition(IcicleFall, "Icicle Fall", "Ice", 4, 26f / 30, IcicleFallEffect.Duration,
                (IcicleFallEffect.Width, IcicleFallEffect.Height, IcicleFallEffect.OriginX, IcicleFallEffect.OriginY),
                IcicleFallEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = IcicleFallEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(SnowflakeBurst, "Snowflake Burst", "Ice", 8, 16f / 30, SnowflakeBurstEffect.Duration,
                (SnowflakeBurstEffect.Width, SnowflakeBurstEffect.Height, SnowflakeBurstEffect.OriginX, SnowflakeBurstEffect.OriginY),
                SnowflakeBurstEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                DefaultActorAnchor = PixelFxLayer.Lower,
                KeepUpright = true,
            },
            new PixelFxDefinition(IceCrystal, "Ice Crystal", "Ice", 21, 3f / 30, IceCrystalEffect.Duration,
                (IceCrystalEffect.Width, IceCrystalEffect.Height, IceCrystalEffect.OriginX, IceCrystalEffect.OriginY),
                IceCrystalEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = IceCrystalEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(IceShatter, "Ice Shatter", "Ice", 6, 16f / 30, IceShatterEffect.Duration,
                (IceShatterEffect.Width, IceShatterEffect.Height, IceShatterEffect.OriginX, IceShatterEffect.OriginY),
                IceShatterEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = IceShatterEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(IceSpikes, "Ice Spikes", "Ice", 3, 24f / 30, IceSpikesEffect.Duration,
                (IceSpikesEffect.Width, IceSpikesEffect.Height, IceSpikesEffect.OriginX, IceSpikesEffect.OriginY),
                IceSpikesEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = IceSpikesEffect.CreateLayerRenderer,
            },
            new PixelFxDefinition(FrostNova, "Frost Nova", "Ice", 4, 29f / 30, FrostNovaEffect.Duration,
                (FrostNovaEffect.Width, FrostNovaEffect.Height, FrostNovaEffect.OriginX, FrostNovaEffect.OriginY),
                FrostNovaEffect.CreateRenderer,
                0x151a3d, 0x212f6b, 0x2c58aa, 0x3a8bd8, 0x62c8f4, 0xa6ecff, 0xdcfbff, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = FrostNovaEffect.CreateLayerRenderer,
                KeepUpright = true,
            },
            new PixelFxDefinition(GroundSlam, "Ground Slam", "Impacts", 5, 0.2f, GroundSlamEffect.Duration,
                (GroundSlamEffect.Width, GroundSlamEffect.Height, GroundSlamEffect.OriginX, GroundSlamEffect.OriginY),
                GroundSlamEffect.CreateRenderer,
                0x2a1712, 0x5e2c1c, 0xa4502a, 0xe8893a, 0xffc764, 0xfff0b4, 0xffffff)
            {
                LayeredStage = PixelFxStage.Single,
                DefaultActorAnchor = PixelFxLayer.Lower,
                CreateLayerRenderer = GroundSlamEffect.CreateLayerRenderer,
            },
        };

        public static IReadOnlyList<PixelFxDefinition> Effects { get; } = Catalog.AsReadOnly();
        private static readonly Dictionary<string, PixelFxDefinition> ById = BuildIndex();

        private static Dictionary<string, PixelFxDefinition> BuildIndex()
        {
            var index = new Dictionary<string, PixelFxDefinition>(Effects.Count, StringComparer.Ordinal);
            foreach (var definition in Effects)
                index.Add(definition.Id, definition);
            return index;
        }

        static PixelFxLibrary()
        {
#if UNITY_EDITOR
            // Discover in edit mode before any window or validation code reads the catalog.
            var types = new List<Type>(UnityEditor.TypeCache.GetTypesDerivedFrom<PixelFxCustomEffect>());
            types.Sort((a, b) => string.CompareOrdinal(a.FullName, b.FullName));
            foreach (var type in types)
            {
                if (type.IsAbstract || type.ContainsGenericParameters) continue;
                try { Register(() => (PixelFxCustomEffect)Activator.CreateInstance(type)); }
                catch (Exception ex) { Debug.LogError($"Cannot register PixelFX effect {type.FullName}: {ex}"); }
            }
#endif
        }

        // A direct generic reference in the project's startup method keeps the constructor in player builds.
        public static void Register<T>() where T : PixelFxCustomEffect, new() => Register(() => new T());

        private static void Register(Func<PixelFxCustomEffect> create)
        {
            var definition = PixelFxCustomEffect.Describe(create);
            if (ById.TryGetValue(definition.Id, out var existing))
            {
                if (existing.CustomType == definition.CustomType) return; // Domain reload disabled.
                throw new InvalidOperationException($"Duplicate PixelFX ID {definition.Id} ({definition.CustomType}, {existing.CustomType}).");
            }
            ById.Add(definition.Id, definition);
            Catalog.Add(definition);
        }

        internal static bool Contains(string id) => id != null && ById.ContainsKey(id);

        public static PixelFxDefinition Get(string id)
        {
            if (id != null && ById.TryGetValue(id, out var definition)) return definition;
            throw new ArgumentException("Unknown PixelFX effect: " + id, nameof(id));
        }

        internal static uint Pack(Color32 c) => (uint)(c.r << 16 | c.g << 8 | c.b);
    }
}
