using UnityEngine;

namespace PixelFx.Samples
{
    [RequireComponent(typeof(PixelFxPlayer))]
    public sealed class PixelFxDemo : MonoBehaviour
    {
        [SerializeField] private PixelFxVariant variant;
        private PixelFxPlayer player;
        private PixelFxPlayback current;
        private SpriteRenderer caster, target;
        private readonly SpriteRenderer[] chainTargets = new SpriteRenderer[3];
        private static readonly int[] ChainOffsets = { 58, 104, 150 };
        private Transform casterMouth, casterNozzle;
        private Transform projectileAnchor;
        private float projectileTime;
        private Sprite actorSprite;
        private Texture2D actorTexture;
        private float layeredTime;
        private bool animateGlitch;
        private bool animateScanner;
        private bool animateField;
        private bool animateFireballActors;
        private bool animateDash;
        private bool animatePound;
        private bool animateSmite;
        private bool animateLance;
        private bool animateCall;
        private bool animateMeteor;
        private bool animatePistol;
        private bool animateRocket;
        private bool animateCombo;
        private Color targetColor;

        private void Start()
        {
            player = GetComponent<PixelFxPlayer>();
            Play(PixelFxLibrary.HeavyCleave);
        }

        private readonly System.Collections.Generic.List<PixelFxDefinition> matches =
            new System.Collections.Generic.List<PixelFxDefinition>();
        private string search = string.Empty, lastSearch;
        private int page;

        private void Filter(string query)
        {
            if (lastSearch == query) return;
            lastSearch = query;
            page = 0;
            matches.Clear();
            foreach (var effect in PixelFxLibrary.Effects)
            {
                if (effect.Name.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    effect.Id.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0 ||
                    effect.Category.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0)
                    matches.Add(effect);
            }
        }

        private void OnGUI()
        {
            if (player == null) return;
            float width = Mathf.Max(1, Screen.width - 16);
            int columns = Mathf.Max(1, Mathf.FloorToInt(width / 144));
            int rows = Mathf.Clamp(Screen.height / 140, 1, 3);
            int capacity = columns * rows;
            bool compact = width < 620;
            float gridTop = compact ? 64 : 36;
            float fieldWidth = Mathf.Max(32, width - 198 - (compact ? 0 : 308));
            GUI.Label(new Rect(8, 9, 48, 24), "Filter");
            search = GUI.TextField(new Rect(56, 8, fieldWidth, 24), search);
            Filter(search.Trim());
            int pages = Mathf.Max(1, (matches.Count + capacity - 1) / capacity);
            page = Mathf.Clamp(page, 0, pages - 1);
            float x = 60 + fieldWidth;
            if (GUI.Button(new Rect(x, 8, 34, 24), "<")) page = (page + pages - 1) % pages;
            GUI.Label(new Rect(x + 40, 10, 70, 24), (page + 1) + " / " + pages);
            if (GUI.Button(new Rect(x + 108, 8, 34, 24), ">")) page = (page + 1) % pages;
            float buttonX = compact ? 8 : x + 146;
            float buttonY = compact ? 36 : 8;
            float half = compact ? Mathf.Min(150, (width - 4) * 0.5f) : 150;
            if (GUI.Button(new Rect(buttonX, buttonY, half, 24), "Layered Fireball")) PlayLayeredFireball();
            if (variant != null && GUI.Button(new Rect(buttonX + half + 4, buttonY, half, 24), "Play Assigned Effect"))
            {
                current?.Stop();
                HideActors();
                current = player.Play(variant, Context());
            }
            if (matches.Count == 0) GUI.Label(new Rect(8, gridTop, width, 24), "No matching effects");
            float cell = width / columns;
            for (int i = 0; i < capacity && page * capacity + i < matches.Count; i++)
            {
                var effect = matches[page * capacity + i];
                var rect = new Rect(8 + i % columns * cell, gridTop + i / columns * 26, cell - 3, 23);
                if (GUI.Button(rect, effect.Name)) PlayExample(effect.Id);
            }
        }

        private void PlayExample(string id)
        {
            switch (id)
            {
                case PixelFxLibrary.FireRing:
                case PixelFxLibrary.MagicCircleCast:
                    PlayGroundEffect(id, groundY: -2f);
                    break;
                case PixelFxLibrary.Fireball: PlayProjectile(id); break;
                case PixelFxLibrary.MeteorCall: PlayMeteorCall(); break;
                case PixelFxLibrary.PistolShots: PlayPistolShots(); break;
                case PixelFxLibrary.RocketLauncher: PlayRocketLauncher(); break;
                case PixelFxLibrary.SwordCombo: PlaySwordCombo(); break;
                case PixelFxLibrary.Arrow: PlayProjectile(id); break;
                case PixelFxLibrary.BulletTracer: PlayProjectile(id); break;
                case PixelFxLibrary.EnergyDisc: PlayProjectile(id); break;
                case PixelFxLibrary.SignalFlare: PlayGroundEffect(id, groundY: -2.8f, scale: 0.8f); break;
                case PixelFxLibrary.HomingMissile: PlayGroundEffect(id, groundY: -1.5f); break;
                case PixelFxLibrary.LaserBolt: PlayProjectile(id); break;
                case PixelFxLibrary.PlasmaShot: PlayProjectile(id); break;
                case PixelFxLibrary.Rocket: PlayProjectile(id); break;
                case PixelFxLibrary.PistolShot: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ShotgunBlast: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SmgBurst: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.MagicMissile: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ClawSwipe: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.DaggerFlurry: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.DoubleSlash: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.HammerSmash: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ScytheReap: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SpearSweep: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SpinSlash: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SwordSlash: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Thrust: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Uppercut: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.WhipCrack: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ZapHit: PlayZapHit(); break;
                case PixelFxLibrary.BulletImpact: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Ricochet: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ArrowShot: PlayArrowShot(); break;
                case PixelFxLibrary.DashStrike: PlayDashStrike(); break;
                case PixelFxLibrary.EarthStomp: PlayEarthStomp(); break;
                case PixelFxLibrary.FireworkBurst: PlayActorBuff(id, follow: false); break;
                case PixelFxLibrary.FireworkRocket: PlayGroundEffect(id, groundY: -2.8f, scale: 0.75f); break;
                case PixelFxLibrary.GroundSlam: PlayGroundEffect(id); break;
                case PixelFxLibrary.GroundPound: PlayGroundPound(); break;
                case PixelFxLibrary.ShieldBlock: PlayGroundEffect(id, groundY: -1f, scale: 1.65f); break;
                case PixelFxLibrary.HeavyLanding: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.BigExplosion: PlayGroundEffect(id, groundY: -2.3f, scale: 0.85f); break;
                case PixelFxLibrary.Nuke: PlayGroundEffect(id, groundY: -2.6f, scale: 0.75f); break;
                case PixelFxLibrary.LightningStrike: PlayGroundEffect(id, groundY: -2.5f, scale: 0.72f); break;
                case PixelFxLibrary.LightningCall: PlayLightningCall(); break;
                case PixelFxLibrary.Thunderclap: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.BarrelExplosion: PlayGroundEffect(id, groundY: -1.5f); break;
                case PixelFxLibrary.Glitch: PlayGlitch(); break;
                case PixelFxLibrary.Scanner: PlayScanner(); break;
                case PixelFxLibrary.HitFlash: PlayHitFlash(); break;
                case PixelFxLibrary.DivineShield: PlayActorBuff(id); break;
                case PixelFxLibrary.Blessing: PlayActorBuff(id); break;
                case PixelFxLibrary.Halo: PlayActorBuff(id, PixelFxLayer.Upper); break;
                case PixelFxLibrary.Heal: PlayActorBuff(id); break;
                case PixelFxLibrary.HealingRing: PlayActorBuff(id); break;
                case PixelFxLibrary.HolyPillar: PlayActorBuff(id); break;
                case PixelFxLibrary.Smite: PlayActorBuff(id); break;
                case PixelFxLibrary.HolySmite: PlayHolySmite(); break;
                case PixelFxLibrary.FeatherBurst: PlayActorBuff(id); break;
                case PixelFxLibrary.Resurrection: PlayActorBuff(id); break;
                case PixelFxLibrary.EmpBlast: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ForceField: PlayForceField(); break;
                case PixelFxLibrary.EnergyCore: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Hologram: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Jetpack: PlayGroundEffect(id, groundY: -0.35f, scale: 1.4f); break;
                case PixelFxLibrary.LaserGrid: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.TeleporterPad: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.TractorBeam: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.WarpIn: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.WarpOut: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.BlackHole: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Curse: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.DarkExplosion: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Eclipse: PlayEclipse(); break;
                case PixelFxLibrary.GraspingHands: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.HexSigil: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.LifeSteal: PlayLifeSteal(); break;
                case PixelFxLibrary.NecroSkulls: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ShadowFlames: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ShadowTendrils: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SoulDrain: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.VoidOrb: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.CoinDrop: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.CoinCollect: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Whirlpool: PlayGroundEffect(id, groundY: -0.6f); break;
                case PixelFxLibrary.CherryBlossoms: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.Clouds: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.FallingLeaves: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.Fireflies: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.Fog: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.GodRays: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.Rain: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.ShootingStars: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.Snow: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.Storm: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.ArcaneBeam: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ArcaneMissiles: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ArcaneOrb: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.BlinkIn: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.BlinkOut: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ManaBurst: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Portal: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.RuneCircle: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.StarFall: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.TimeStop: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Blizzard: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.Aurora: PlayGroundEffect(id, groundY: -2.4f); break;
                case PixelFxLibrary.WaveCrash: PlayGroundEffect(id, groundY: -0.9f); break;
                case PixelFxLibrary.Waterfall: PlayGroundEffect(id, groundY: -1.65f); break;
                case PixelFxLibrary.WaterOrb: PlayGroundEffect(id, groundY: -1.4f); break;
                case PixelFxLibrary.Splash: PlayGroundEffect(id, groundY: -0.7f); break;
                case PixelFxLibrary.Ripples: PlayGroundEffect(id, groundY: -0.2f); break;
                case PixelFxLibrary.RainSplash: PlayGroundEffect(id, groundY: -0.3f); break;
                case PixelFxLibrary.Geyser: PlayGroundEffect(id, groundY: -1.8f); break;
                case PixelFxLibrary.Fountain: PlayGroundEffect(id, groundY: -1.3f); break;
                case PixelFxLibrary.Drip: PlayGroundEffect(id, groundY: -1.3f); break;
                case PixelFxLibrary.Bubbles: PlayGroundEffect(id, groundY: -1.3f); break;
                case PixelFxLibrary.Confetti: PlayGroundEffect(id, groundY: -1.5f); break;
                case PixelFxLibrary.Disintegrate: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.DissolveBurn: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.EggHatch: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Poof: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.RespawnBeam: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ShatterDeath: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SoulRise: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SpawnPortal: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SummonRise: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Bleeding: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Burning: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Charmed: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Confused: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Cursed: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Frozen: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Haste: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Petrified: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Poisoned: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Rage: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Sleep: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Slowed: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Stunned: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.LevelUp: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.Exclamation: PlayGroundEffect(id, groundY: -1f, scale: 32f / 18f); break;
                case PixelFxLibrary.FrostNova: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.IceSpikes: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.IceShatter: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.IceCrystal: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SnowflakeBurst: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.IcicleFall: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.IceLanceThrow: PlayIceLanceThrow(); break;
                case PixelFxLibrary.BlizzardVortex: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.Freeze: PlayGroundEffect(id, groundY: -1f, scale: 1.65f); break;
                case PixelFxLibrary.FlamePillar: PlayGroundEffect(id); break;
                case PixelFxLibrary.FireTornado: PlayGroundEffect(id); break;
                case PixelFxLibrary.PlasmaExplosion: PlayActorBuff(id, follow: false); break;
                case PixelFxLibrary.FrostBreath:
                    EnsureActors();
                    PlayDirectedFire(id, casterMouth);
                    break;
                case PixelFxLibrary.FireBreath:
                    EnsureActors();
                    PlayDirectedFire(id, casterMouth);
                    break;
                case PixelFxLibrary.WaterJet:
                case PixelFxLibrary.Flamethrower:
                    EnsureActors();
                    PlayDirectedFire(id, casterNozzle);
                    break;
                case PixelFxLibrary.BallLightning: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.PlasmaBall: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.SparkArc: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.StormCloud: PlayGroundEffect(id, groundY: -1f, scale: 0.8f); break;
                case PixelFxLibrary.TeslaCoil: PlayGroundEffect(id, groundY: -1f); break;
                case PixelFxLibrary.ChainLightning: PlayChainLightning(); break;
                case PixelFxLibrary.ChargeUp: PlayChargeUp(); break;
                case PixelFxLibrary.Electrified: PlayElectrified(); break;
                case PixelFxLibrary.Meteor: PlayGroundEffect(id); break;
                case PixelFxLibrary.DirtExplosion: PlayGroundEffect(id, groundY: -2.1f); break;
                case PixelFxLibrary.Grenade: PlayGroundEffect(id); break;
                case PixelFxLibrary.SmokeBomb: PlayGroundEffect(id); break;
                default: Play(id); break;
            }
        }

        public void Play(string effect)
        {
            current?.Stop();
            HideActors();
            if (effect.StartsWith("transitions/", System.StringComparison.Ordinal))
            {
                var camera = Camera.main;
                if (!camera) camera = Object.FindObjectOfType<Camera>();
                if (camera && camera.orthographic)
                {
                    // Uniformly cover the view around its center. The authored pivot is the upper left.
                    var settings = PixelFxLibrary.Get(effect).Defaults();
                    float halfHeight = camera.orthographicSize * Mathf.Max(1, camera.aspect * 9f / 16f);
                    settings.scale = halfHeight * 64f / 180;
                    var center = camera.transform.position;
                    current = player.Play(effect, settings, new PixelFxContext
                    {
                        Position = new Vector3(center.x - halfHeight * 16f / 9f, center.y + halfHeight, transform.position.z),
                    });
                    return;
                }
            }
            current = player.Play(effect, context: Context());
        }

        private void PlaySwordCombo()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            targetColor = target.color;
            animateCombo = true;
            layeredTime = 0;
            MoveComboActors();
            current = player.Play(PixelFxLibrary.SwordCombo, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Upper, follow: false),
                Hits = new[] { new PixelFxHit(target.transform.position, 1, new PixelFxActorBinding(target, PixelFxLayer.Middle)) },
            });
            current.Completed += _ => HideActors();
        }

        // Only the sample moves the actors. The shared canvas stays at the initial foot point.
        private void MoveComboActors()
        {
            float t = layeredTime;
            var origin = transform.position + Vector3.down;
            float advance = 10 * (Mathf.InverseLerp(0.30f, 0.50f, t) + Mathf.InverseLerp(0.77f, 1.04f, t));
            float hit = t < 0.56f ? 0.06f : t < 0.66f ? 0.56f : t < 1.375f ? 0.66f : 1.375f;
            float age = t - hit;
            float push = age < 0 ? 0 : Mathf.Lerp(hit == 1.375f ? 3.2f : hit == 0.56f ? 1.4f : 2.8f, 0, age / 0.2f);
            float lift = hit == 1.375f ? 8 * Mathf.Sin(Mathf.PI * Mathf.Clamp01(age / 0.32f)) : 0;
            caster.transform.position = origin + Vector3.right * (advance / 32);
            target.transform.position = origin + new Vector3(118 + push, lift) / 32;
            target.color = age >= 0 && age < 0.07f ? Color.white : targetColor;
        }

        private const float RocketScale = 0.8f;

        private void PlayRocketLauncher()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            targetColor = target.color;
            animateRocket = true;
            layeredTime = 0;
            MoveRocketActors();
            var settings = PixelFxLibrary.Get(PixelFxLibrary.RocketLauncher).Defaults();
            settings.scale = RocketScale;
            current = player.Play(PixelFxLibrary.RocketLauncher, settings, new PixelFxContext
            {
                CastBinding = new PixelFxActorBinding(caster, PixelFxLayer.Upper, follow: false),
                Binding = new PixelFxActorBinding(target, PixelFxLayer.Middle, follow: false),
            });
            current.Completed += _ => HideActors();
        }

        private void MoveRocketActors()
        {
            float t = layeredTime;
            var start = transform.position + Vector3.down * 1.5f;
            float recoil = t < 0.6f ? 0 : Mathf.Lerp(-6, 0, Mathf.InverseLerp(2.06f, 3.36f, t));
            float push = t < 1.16f ? 0 : Mathf.Lerp(3.8f, 0, (t - 1.16f) / 0.9f);
            caster.transform.position = start + Vector3.right * (recoil * RocketScale / 32);
            target.transform.position = start + Vector3.right * ((200 + push) * RocketScale / 32);
            target.color = t >= 1.16f && t < 5.96f ? (Color)new Color32(64, 42, 52, 255) : targetColor;
        }

        private void PlayPistolShots()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            animatePistol = true;
            layeredTime = 0;
            MovePistolActors();
            current = player.Play(PixelFxLibrary.PistolShots, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Upper, follow: false),
                Hits = new[] { new PixelFxHit(target.transform.position, 1, new PixelFxActorBinding(target, PixelFxLayer.Upper)) },
            });
            current.Completed += _ => HideActors();
        }

        // Sample-only recoil and hit reactions. The move stays at the shooter's initial feet.
        private void MovePistolActors()
        {
            float t = layeredTime;
            float fire = t < 0.42f ? 0.14f : t < 0.7f ? 0.42f : 0.7f;
            float hit = t < 0.54f ? 0.26f : t < 0.82f ? 0.54f : 0.82f;
            float kick = t < fire ? 0 : 1 - Mathf.InverseLerp(fire, fire + 0.14f, t);
            float push = t < hit ? 0 : 1 - Mathf.InverseLerp(hit, hit + 0.18f, t);
            var origin = transform.position + Vector3.down * 0.5f;
            caster.transform.position = origin + new Vector3(-4, 2) * (kick / 32);
            target.transform.position = origin + Vector3.right * ((180 + push * (hit == 0.54f ? -3 : 4)) / 32);
        }

        private const float MeteorScale = 0.75f;

        private void PlayMeteorCall()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            targetColor = target.color;
            layeredTime = 0;
            animateMeteor = true;
            MoveMeteorActors();
            var settings = PixelFxLibrary.Get(PixelFxLibrary.MeteorCall).Defaults();
            settings.scale = MeteorScale;
            current = player.Play(PixelFxLibrary.MeteorCall, settings, new PixelFxContext
            {
                CastBinding = new PixelFxActorBinding(caster, PixelFxLayer.Middle),
                Binding = new PixelFxActorBinding(target, PixelFxLayer.Middle, follow: false),
            });
            current.Completed += _ => HideActors();
        }

        // The game drives the gestures and restores the target after the charred pose.
        private void MoveMeteorActors()
        {
            float t = layeredTime;
            var start = transform.position + Vector3.down * 1.5f;
            float point = t < 1.52f ? 0 : t < 2.05f ? 5 : Mathf.Lerp(-3, 0, (t - 2.05f) / 1.7f);
            float lift = t < 1.52f ? Mathf.InverseLerp(0.75f, 1.4f, t) * 3 : -Mathf.Abs(point);
            caster.transform.position = start + new Vector3(point, lift) / 32;
            float push = t < 2.05f ? 0 : Mathf.Lerp(3.8f, 0, (t - 2.05f) / 0.9f);
            target.transform.position = start + Vector3.right * ((170 * MeteorScale + push) / 32);
            target.color = t >= 2.05f && t < 5.95f ? (Color)new Color32(64, 42, 52, 255) : targetColor;
        }

        private void PlayLightningCall()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            targetColor = target.color;
            layeredTime = 0;
            animateCall = true;
            MoveCallActors();
            var settings = PixelFxLibrary.Get(PixelFxLibrary.LightningCall).Defaults();
            settings.scale = CallScale;
            current = player.Play(PixelFxLibrary.LightningCall, settings, new PixelFxContext
            {
                Binding = new PixelFxActorBinding(target, PixelFxLayer.Middle, follow: false),
            });
            current.Completed += _ => HideActors();
        }

        // Keep the sky below the toolbar. The sample animates the actors around a fixed strike.
        private const float CallScale = 0.72f;

        private void MoveCallActors()
        {
            var origin = transform.position + Vector3.down * 1.5f;
            float t = layeredTime;
            float bend = t < 0.76f ? 0 : 1 - Mathf.InverseLerp(0.76f, 2, t);
            caster.transform.position = origin + new Vector3(5, -5) * (bend / 32);
            bool shocked = t >= 0.76f && t < 2.5f;
            float age = t - (t >= 1.26f ? 1.26f : t >= 1.04f ? 1.04f : 0.76f);
            float jolt = shocked ? Mathf.Sin(age * 62) * Mathf.Clamp01(1 - age / 0.2f) * 3 : 0;
            target.transform.position = origin + Vector3.right * ((130 * CallScale + jolt) / 32);
            target.color = shocked ? (age < 0.05f ? Color.white : (Color)new Color32(173, 151, 255, 255)) : targetColor;
        }

        private void PlayHolySmite()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            animateSmite = true;
            layeredTime = 0;
            targetColor = target.color;
            target.transform.position = transform.position + Vector3.right * (118f / 32);
            MoveSmiteActors();
            current = player.Play(PixelFxLibrary.HolySmite, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(target, PixelFxLayer.Middle, follow: false),
            });
            current.Completed += _ => HideActors();
        }

        // The cast cue and temporary holy tint belong to the sample, independent of the bolt simulation.
        private void MoveSmiteActors()
        {
            const float strike = 0.47f;
            float bend = layeredTime < strike ? 0 : 1 - Mathf.InverseLerp(strike, 1.7f, layeredTime);
            caster.transform.position = transform.position + new Vector3(5, -5) * (bend / 32);
            target.color = layeredTime >= strike && layeredTime < 2.3f
                ? (layeredTime < 0.52f ? Color.white : (Color)new Color32(255, 244, 192, 255))
                : targetColor;
        }

        private void PlayGroundPound()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            layeredTime = 0;
            animatePound = true;
            MovePoundActors();
            current = player.Play(PixelFxLibrary.GroundPound, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Middle, follow: false),
            });
            current.Completed += _ => HideActors();
        }

        // Only the sample moves the actors. Snapshot the feet before takeoff.
        private void MovePoundActors()
        {
            float t = layeredTime;
            float rise = Mathf.Clamp01((t - 0.03f) / 0.23f);
            float fall = Mathf.Clamp01((t - 0.42f) / 0.2f);
            float jump = 62 * (rise * (2 - rise) - fall * fall);
            float first = Mathf.Clamp01((t - 0.76f) / 0.3f);
            float second = Mathf.Clamp01((t - 1.06f) / 0.22f);
            float lift = 4 * (14 * first * (1 - first) + 6 * second * (1 - second));
            caster.transform.position = transform.position + Vector3.up * (jump / 32);
            target.transform.position = transform.position + new Vector3(80 + 8 * first - 4 * second, lift) / 32;
        }

        private void PlayEarthStomp()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            caster.transform.position = transform.position + Vector3.up;
            target.transform.position = caster.transform.position + Vector3.right * (112f / 32);
            current = player.Play(PixelFxLibrary.EarthStomp, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(target, PixelFxLayer.Middle, follow: false),
            });
            current.Completed += _ => HideActors();
        }

        private void PlayDashStrike()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            caster.transform.position = transform.position + Vector3.up;
            target.transform.position = caster.transform.position + Vector3.right * (176f / 32);
            current = player.Play(PixelFxLibrary.DashStrike, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Upper, follow: false),
                Hits = new[] { new PixelFxHit(target.transform.position, 1, new PixelFxActorBinding(target, PixelFxLayer.Upper)) },
            });
            layeredTime = 0;
            animateDash = true;
            current.Completed += _ => HideActors();
        }

        // The sample drives its own actor. The effect never changes the game's transforms.
        private void MoveDashActor()
        {
            float t = layeredTime;
            float x = t < 0.16f ? Mathf.Lerp(8, 116, t / 0.16f) : Mathf.Lerp(116, 0, (t - 1.32f) / 0.42f);
            float hop = Mathf.Sin(Mathf.PI * Mathf.Clamp01((t - 1.32f) / 0.42f)) * 18;
            caster.transform.position = transform.position + Vector3.up + new Vector3(x, hop) / 32;
        }

        private void PlayIceLanceThrow()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = target.enabled = true;
            caster.transform.position = transform.position + Vector3.up;
            target.transform.position = caster.transform.position + Vector3.right * (170f / 32);
            targetColor = target.color;
            animateLance = true;
            layeredTime = 0;
            var landing = target.transform.position;
            current = player.Play(PixelFxLibrary.IceLanceThrow, context: new PixelFxContext
            {
                CastBinding = new PixelFxActorBinding(caster, PixelFxLayer.Upper, follow: false),
                LaunchPoint = caster.transform.position + Vector3.right * (34f / 32),
                LandingPoint = landing,
                Hits = new[] { new PixelFxHit(landing, 1, new PixelFxActorBinding(target, PixelFxLayer.Upper, target.transform)) },
            });
            current.Completed += _ => HideActors();
        }

        private void MoveLanceActors()
        {
            float thrust = layeredTime < 0.8f ? 0 : 1 - Mathf.InverseLerp(1.44f, 2.04f, layeredTime);
            caster.transform.position = transform.position + Vector3.up + Vector3.right * (thrust * 12 / 32);
            bool frozen = layeredTime >= 1.14f && layeredTime < 2.75f;
            float shake = frozen ? Mathf.Sin((layeredTime - 1.14f) * 64) * 1.4f : 0;
            target.transform.position = transform.position + Vector3.up + Vector3.right * ((170 + shake) / 32);
            target.color = frozen ? (Color)new Color32(168, 232, 255, 255) : targetColor;
        }

        // The game moves the anchor while the clip animates the projectile and wake.
        private void PlayProjectile(string id)
        {
            current?.Stop();
            HideActors();
            if (projectileAnchor == null)
            {
                projectileAnchor = new GameObject("Projectile Anchor").transform;
                projectileAnchor.SetParent(transform, false);
            }
            projectileTime = 0;
            projectileAnchor.position = transform.position;
            projectileAnchor.gameObject.SetActive(true);
            current = player.Play(id, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(null, PixelFxLayer.Upper, projectileAnchor),
                Direction = Vector2.right,
            });
            current.Completed += _ => projectileAnchor.gameObject.SetActive(false);
        }

        private void PlayArrowShot()
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = target.enabled = true;
            caster.transform.position = transform.position + Vector3.up;
            target.transform.position = caster.transform.position + Vector3.right * (180f / 32);
            var hit = target.transform.position;
            current = player.Play(PixelFxLibrary.ArrowShot, context: new PixelFxContext
            {
                CastBinding = new PixelFxActorBinding(caster, PixelFxLayer.Upper, follow: false),
                LaunchPoint = caster.transform.position + Vector3.right * (30f / 32),
                LandingPoint = hit,
                Hits = new[] { new PixelFxHit(hit, 1, new PixelFxActorBinding(target, PixelFxLayer.Upper, target.transform, false)) },
            });
            current.Completed += _ => HideActors();
        }

        private void PlayLayeredFireball()
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = target.enabled = true;
            animateFireballActors = true;
            layeredTime = 0;
            MoveActors();
            Vector3 hit = target.bounds.center;
            current = player.Play(PixelFxLibrary.FireballThrow, context: new PixelFxContext
            {
                CastBinding = new PixelFxActorBinding(caster, PixelFxLayer.Middle),
                LandingPoint = hit,
                Hits = new[] { new PixelFxHit(hit, 1, new PixelFxActorBinding(target, PixelFxLayer.Upper, target.transform)) },
            });
            current.Completed += _ => HideActors();
        }

        private void PlayElectrified()
        {
            EnsureActors();
            PlayGroundEffect(PixelFxLibrary.Electrified, groundY: -1f, scale: 32f / actorSprite.pixelsPerUnit);
        }

        private void PlayChargeUp()
        {
            EnsureActors();
            PlayGroundEffect(PixelFxLibrary.ChargeUp, groundY: -1f, scale: 32f / actorSprite.pixelsPerUnit);
        }

        private void PlayChainLightning()
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = true;
            target.enabled = false;
            caster.transform.position = transform.position + Vector3.left * 0.85f;
            // Match the hand and all three fixed links to the sample actors' pixel scale.
            float ppu = actorSprite.pixelsPerUnit;
            for (int i = 0; i < chainTargets.Length; i++)
            {
                if (chainTargets[i] == null)
                    chainTargets[i] = CreateActor("Chain target " + (i + 1), target.color, caster.sortingOrder);
                chainTargets[i].transform.position = caster.transform.position + Vector3.right * (ChainOffsets[i] / ppu);
                chainTargets[i].enabled = true;
            }
            var settings = PixelFxLibrary.Get(PixelFxLibrary.ChainLightning).Defaults();
            settings.scale = 32f / ppu;
            current = player.Play(PixelFxLibrary.ChainLightning, settings, new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Middle, follow: false)
            });
            current.Completed += _ => HideActors();
        }

        private void PlayForceField()
        {
            // Keep the shield centered on the initial ground point while the dummy recoils.
            PlayGroundEffect(PixelFxLibrary.ForceField, groundY: -1f, scale: 1.65f);
            layeredTime = 0;
            animateField = true;
            MoveFieldActor();
        }

        private void MoveFieldActor()
        {
            float t = layeredTime;
            float heavy = t < 0.42f ? 0 : 1 - Mathf.InverseLerp(0.42f, 0.7f, t);
            float light = t < 1.5f ? 0 : 1 - Mathf.InverseLerp(1.5f, 1.75f, t);
            float shift = t < 0.42f ? 0 : t < 0.7f ? -1 - heavy : t < 1.1f ? -1 + Mathf.InverseLerp(0.7f, 1.1f, t) : -2 * light;
            float crouch = (3 + 2 * heavy + light) / 36;
            caster.transform.localScale = new Vector3(1, 1 - crouch, 1);
            caster.transform.localRotation = Quaternion.Euler(0, 0, -1 + 4 * heavy + 3 * light);
            caster.transform.position = transform.position + new Vector3(3.3f + shift / 18, -crouch, 0);
        }

        private void PlayEclipse()
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = true;
            target.enabled = false;
            // Put the actor across the left rim so the moon and the far rays are both visible.
            caster.transform.position += transform.position - caster.bounds.center + Vector3.left * (20f / 32);
            current = player.Play(PixelFxLibrary.Eclipse, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Middle, transform, follow: false)
            });
            current.Completed += _ => HideActors();
        }

        private void PlayLifeSteal()
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = target.enabled = true;
            float ppu = actorSprite.pixelsPerUnit;
            caster.transform.position = transform.position + Vector3.right * 0.4f;
            target.transform.position = caster.transform.position + Vector3.right * (104f / ppu);
            // Both actors sit between the wound and the returning orbs.
            int targetOrder = target.sortingOrder;
            target.sortingOrder = caster.sortingOrder;
            var settings = PixelFxLibrary.Get(PixelFxLibrary.LifeSteal).Defaults();
            settings.scale = 32f / ppu;
            current = player.Play(PixelFxLibrary.LifeSteal, settings, new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Middle, follow: false)
            });
            current.Completed += _ =>
            {
                target.sortingOrder = targetOrder;
                HideActors();
            };
        }

        private void PlayGroundEffect(string effect, float groundY = 0, float scale = 1)
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = true;
            target.enabled = false;
            float startX = effect == PixelFxLibrary.IceSpikes || effect == PixelFxLibrary.MagicMissile ||
                effect == PixelFxLibrary.ArcaneMissiles ||
                effect == PixelFxLibrary.ArcaneBeam ||
                effect == PixelFxLibrary.SoulDrain || effect == PixelFxLibrary.Disintegrate ? 0 : 3.3f;
            caster.transform.position = transform.position + new Vector3(startX, groundY + 1, 0);
            var settings = PixelFxLibrary.Get(effect).Defaults();
            settings.scale *= scale;
            current = player.Play(effect, settings, new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster,
                    effect == PixelFxLibrary.Whirlpool || effect == PixelFxLibrary.Aurora ||
                    effect == PixelFxLibrary.Clouds ||
                    effect == PixelFxLibrary.ShootingStars ? PixelFxLayer.Lower :
                    effect == PixelFxLibrary.SnowflakeBurst || effect == PixelFxLibrary.BallLightning ||
                    effect == PixelFxLibrary.PlasmaBall || effect == PixelFxLibrary.SparkArc ||
                    effect == PixelFxLibrary.StormCloud || effect == PixelFxLibrary.TeslaCoil ||
                    effect == PixelFxLibrary.ClawSwipe || effect == PixelFxLibrary.DaggerFlurry ||
                    effect == PixelFxLibrary.DoubleSlash || effect == PixelFxLibrary.SwordSlash ||
                    effect == PixelFxLibrary.SignalFlare || effect == PixelFxLibrary.MagicMissile ||
                    effect == PixelFxLibrary.PistolShot || effect == PixelFxLibrary.ShotgunBlast ||
                    effect == PixelFxLibrary.SmgBurst ||
                    effect == PixelFxLibrary.ArcaneBeam ||
                    effect == PixelFxLibrary.Sleep || effect == PixelFxLibrary.Exclamation ||
                    effect == PixelFxLibrary.Thrust || effect == PixelFxLibrary.Uppercut || effect == PixelFxLibrary.WhipCrack
                        ? PixelFxLayer.Upper : PixelFxLayer.Middle, follow: false)
            });
            current.Completed += _ => HideActors();
        }

        private void PlayDirectedFire(string effect, Transform anchor)
        {
            current?.Stop();
            caster.enabled = true;
            target.enabled = false;
            caster.transform.position = transform.position + new Vector3(-0.8f, -0.65f, 0);
            current = player.Play(effect, context: new PixelFxContext
            {
                Direction = Vector2.right,
                Binding = new PixelFxActorBinding(caster,
                    effect == PixelFxLibrary.FrostBreath ? PixelFxLayer.Middle : PixelFxLayer.Upper, anchor),
            });
            current.Completed += _ => HideActors();
        }

        private void PlayZapHit()
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = false;
            target.enabled = true;
            target.transform.position = transform.position + new Vector3(3.3f, 0, 0);
            current = player.Play(PixelFxLibrary.ZapHit, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(target, PixelFxLayer.Upper)
            });
            current.Completed += _ => HideActors();
        }

        private void PlayScanner()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = true;
            animateScanner = true;
            layeredTime = 0;
            MoveScannerActor();
            var settings = PixelFxLibrary.Get(PixelFxLibrary.Scanner).Defaults();
            settings.scale = 32f / 18;
            current = player.Play(PixelFxLibrary.Scanner, settings, new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Upper)
            });
            current.Completed += _ => HideActors();
        }

        private void MoveScannerActor()
        {
            // The rigid Demo sprite straightens at lock and tilts at OK.
            float t = layeredTime;
            float release = Mathf.Clamp01((2.8f - t) / 0.3f);
            float stretch = t >= 0.3f && t < 1.85f ? 1f / 36 : 0;
            caster.transform.localScale = new Vector3(1, 1 + stretch, 1);
            caster.transform.localRotation = Quaternion.Euler(0, 0, t >= 1.85f ? 5 * release : 0);
            caster.transform.position = transform.position + new Vector3(3.3f, stretch, 0);
        }

        private void PlayGlitch()
        {
            current?.Stop();
            HideActors();
            EnsureActors();
            caster.enabled = true;
            animateGlitch = true;
            layeredTime = 0;
            MoveGlitchActor();
            var settings = PixelFxLibrary.Get(PixelFxLibrary.Glitch).Defaults();
            settings.scale = 32f / 18; // One effect pixel per native dummy texel.
            current = player.Play(PixelFxLibrary.Glitch, settings, new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, PixelFxLayer.Upper)
            });
            current.Completed += _ => HideActors();
        }

        private void MoveGlitchActor()
        {
            // Approximate the upstream snap poses on the Demo's single rigid sprite.
            float t = layeredTime;
            bool a = (t >= 0.3f && t < 0.37f) || (t >= 0.44f && t < 0.53f)
                || (t >= 1.7f && t < 1.8f) || (t >= 1.9f && t < 2);
            bool b = (t >= 0.37f && t < 0.44f) || (t >= 1.1f && t < 1.23f)
                || (t >= 1.8f && t < 1.9f) || (t >= 2 && t < 2.07f);
            int lean = a ? 1 : b ? -1 : 0;
            float crouch = (a ? 1 : t >= 1.8f && t < 1.9f ? 3 : 0) / 36f;
            caster.transform.localRotation = Quaternion.Euler(0, 0, -lean * 5);
            caster.transform.localScale = new Vector3(1, 1 - crouch, 1);
            caster.transform.position = transform.position + new Vector3(3.3f + lean / 18f, -crouch, 0);
        }

        private void PlayHitFlash()
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = false;
            target.enabled = true;
            target.transform.position = transform.position + new Vector3(3.3f, 1.3f, 0);
            current = player.Play(PixelFxLibrary.HitFlash, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(target, PixelFxLayer.Upper)
            });
        }

        private void PlayActorBuff(string effect, PixelFxLayer layer = PixelFxLayer.Middle, bool follow = true)
        {
            current?.Stop();
            EnsureActors();
            caster.enabled = true;
            target.enabled = false;
            caster.transform.position = transform.position + new Vector3(3.3f, 1, 0);
            current = player.Play(effect, context: new PixelFxContext
            {
                Binding = new PixelFxActorBinding(caster, layer, follow: follow)
            });
            current.Completed += _ => HideActors();
        }

        private void EnsureActors()
        {
            if (caster != null) return;
            CreateActorSprite();
            caster = CreateActor("Caster A", new Color32(111, 188, 240, 255), 10);
            target = CreateActor("Target B", new Color32(138, 211, 149, 255), 20);
            casterMouth = new GameObject("Mouth").transform;
            casterMouth.SetParent(caster.transform, false);
            casterMouth.localPosition = new Vector3(0.28f, 0.65f, 0);
            casterNozzle = new GameObject("Nozzle").transform;
            casterNozzle.SetParent(caster.transform, false);
            casterNozzle.localPosition = new Vector3(0.48f, 0.22f, 0);
        }

        private void Update()
        {
            if (projectileAnchor != null && projectileAnchor.gameObject.activeSelf)
            {
                projectileTime += Time.deltaTime;
                projectileAnchor.position = transform.position + Vector3.right * (6 * Mathf.Clamp01(projectileTime / current.Duration));
                return;
            }
            if (animateScanner)
            {
                layeredTime += Time.deltaTime;
                MoveScannerActor();
                return;
            }
            if (animateGlitch)
            {
                layeredTime += Time.deltaTime;
                MoveGlitchActor();
                return;
            }
            if (animateField)
            {
                layeredTime += Time.deltaTime;
                MoveFieldActor();
                return;
            }
            if ((!animateFireballActors && !animateDash && !animatePound && !animateSmite && !animateLance && !animateCall && !animateMeteor
                && !animatePistol && !animateRocket && !animateCombo)
                || caster == null || !caster.enabled || !target.enabled) return;
            layeredTime += Time.deltaTime;
            if (animateDash) { MoveDashActor(); return; }
            if (animatePound) { MovePoundActors(); return; }
            if (animateSmite) { MoveSmiteActors(); return; }
            if (animateLance) { MoveLanceActors(); return; }
            if (animateCall) { MoveCallActors(); return; }
            if (animateMeteor) { MoveMeteorActors(); return; }
            if (animatePistol) { MovePistolActors(); return; }
            if (animateRocket) { MoveRocketActors(); return; }
            if (animateCombo) { MoveComboActors(); return; }
            MoveActors();
        }

        private void MoveActors()
        {
            var start = transform.position + Vector3.up * 0.7f;
            caster.transform.position = start + Vector3.up * (0.32f * Mathf.Sin(layeredTime * 4));
            target.transform.position = start + new Vector3(4.89f, Mathf.Sin(Mathf.Max(0, layeredTime - 1.5f) * 3) * 0.55f);
        }

        private SpriteRenderer CreateActor(string label, Color color, int sortOrder)
        {
            var actor = new GameObject(label, typeof(SpriteRenderer));
            actor.transform.SetParent(transform, false);
            var renderer = actor.GetComponent<SpriteRenderer>();
            renderer.sprite = actorSprite;
            renderer.color = color;
            renderer.sortingOrder = sortOrder;
            return renderer;
        }

        private void CreateActorSprite()
        {
            const int width = 18, height = 36;
            actorTexture = new Texture2D(width, height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var pixels = new Color32[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                bool inside = y < 13 ? (x >= 3 && x < 8) || (x >= 10 && x < 15)
                    : y < 27 ? x >= 1 && x < 17 : x >= 4 && x < 14 && y < 35;
                if (inside) pixels[x + y * width] = x < 5 ? new Color32(151, 151, 151, 255) : new Color32(235, 235, 235, 255);
            }
            actorTexture.SetPixels32(pixels);
            actorTexture.Apply(false, false);
            actorSprite = Sprite.Create(actorTexture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 18);
        }

        private void HideActors()
        {
            if ((animateField || animateGlitch || animateScanner) && caster != null)
            {
                caster.transform.localScale = Vector3.one;
                caster.transform.localRotation = Quaternion.identity;
            }
            animateGlitch = false;
            animateScanner = false;
            animateField = false;
            animateFireballActors = false;
            animateDash = false;
            animatePound = false;
            if ((animateSmite || animateLance || animateCall || animateMeteor || animateRocket || animateCombo) && target != null) target.color = targetColor;
            animateMeteor = false;
            animatePistol = false;
            animateRocket = false;
            animateCombo = false;
            animateCall = false;
            animateLance = false;
            animateSmite = false;
            if (caster != null) caster.enabled = target.enabled = false;
            foreach (var actor in chainTargets)
                if (actor != null) actor.enabled = false;
        }

        private void OnDestroy()
        {
            if (actorSprite != null) Destroy(actorSprite);
            if (actorTexture != null) Destroy(actorTexture);
        }

        private PixelFxContext Context()
        {
            Vector3 start = transform.position;
            Vector3 target = start + new Vector3(4.89f, 0, 0);
            return new PixelFxContext
            {
                Position = start,
                LaunchPoint = start,
                LandingPoint = target,
                Hits = new[] { new PixelFxHit(target), new PixelFxHit(target + new Vector3(2.15f, 0.75f), 0.5f) },
            };
        }
    }
}
