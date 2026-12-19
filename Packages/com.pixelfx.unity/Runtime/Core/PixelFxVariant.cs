using System;
using UnityEngine;

namespace PixelFx
{
    public enum PixelFxQuality { Full, Simplified, Off }

    [Serializable]
    public sealed class PixelFxSettings
    {
        [Serializable]
        private struct Value
        {
            public string key;
            public float value;
        }

        [SerializeField] private Value[] parameters;

        public float GetParameter(string key)
        {
            if (parameters != null)
                foreach (var entry in parameters)
                    if (entry.key == key) return entry.value;
            throw new ArgumentException("Unknown PixelFX parameter: " + key, nameof(key));
        }

        public void SetParameter(string key, float value)
        {
            if (parameters != null)
                for (int i = 0; i < parameters.Length; i++)
                    if (parameters[i].key == key) { parameters[i].value = value; return; }
            throw new ArgumentException("Unknown PixelFX parameter: " + key, nameof(key));
        }

        // Resolve by stable keys so reordering or extending the script does not break saved variants.
        internal void ResolveParameters(PixelFxParameter[] specs)
        {
            var values = new Value[specs.Length];
            for (int i = 0; i < specs.Length; i++)
            {
                var spec = specs[i];
                float value = spec.LegacyValue?.Invoke(this) ?? spec.Default;
                if (parameters != null)
                    foreach (var saved in parameters)
                        if (saved.key == spec.Key) { value = saved.value; break; }
                values[i] = new Value { key = spec.Key, value = spec.Clamp(value) };
            }
            parameters = values;
        }

        public int seed;
        public Color[] palette;
        public Color[] sparkPalette;
        public Color[] impactPalette;
        public Color[] glowPalette;
        public Color[] cloudPalette;
        public Color[] rainPalette;
        public Color[] copperPalette;
        public Color[] steelPalette;
        public Color[] paintPalette;
        public Color[] stonePalette;
        public Color[] woodPalette;
        [ColorUsage(false)] public Color wind = new Color32(0xb8, 0xc8, 0xe8, 255);
        [ColorUsage(false)] public Color coverColor = new Color32(0x0b, 0x0a, 0x10, 255);
        public Vector2 focus = new Vector2(160, 100);
        [Range(0.15f, 4)] public float scale = 1;
        [Range(0.1f, 4)] public float playbackSpeed = 1;
        [Range(0, 2)] public float glow = 1;
        [Range(0.4f, 1.7f)] public float bladeWidth = 1;
        [Range(SpinSlashEffect.MinRadius, SpinSlashEffect.MaxRadius)] public float radius = SpinSlashEffect.DefaultRadius;
        [Range(0, 2)] public float sparks = 1;
        [Range(0, 4)] public float castDuration = 0.95f;
        [Range(0.25f, 40)] public float flightSpeed = 10.625f;
        [Range(0.3f, 2)] public float blastSize = 1;
        [Range(BulletTracerEffect.MinLength, BulletTracerEffect.MaxLength)] public float tracerLength = BulletTracerEffect.DefaultLength;
        [Range(BulletTracerEffect.MinSpeed, BulletTracerEffect.MaxSpeed)] public float tracerSpeed = BulletTracerEffect.DefaultSpeed;
        [Range(RocketEffect.MinSpeed, RocketEffect.MaxSpeed)] public float rocketSpeed = RocketEffect.DefaultSpeed;
        [Range(WarpInEffect.MinWidth, WarpInEffect.MaxWidth)] public float warpWidth = WarpInEffect.DefaultWidth;
        [Range(SpawnPortalEffect.MinWidth, SpawnPortalEffect.MaxWidth)] public float portalWidth = SpawnPortalEffect.DefaultWidth;
        [Range(JetpackEffect.MinLength, JetpackEffect.MaxLength)] public int jetLength = JetpackEffect.DefaultLength;
        [Range(ForceFieldEffect.MinRadius, ForceFieldEffect.MaxRadius)] public int fieldRadius = ForceFieldEffect.DefaultRadius;
        [Range(EmpBlastEffect.MinRadius, EmpBlastEffect.MaxRadius)] public float empRadius = EmpBlastEffect.MaxRadius;
        [ColorUsage(false)] public Color fringe = new Color32(0xff, 0x5a, 0xd8, 255);
        [Range(PlasmaShotEffect.MinSize, PlasmaShotEffect.MaxSize)] public float plasmaSize = PlasmaShotEffect.DefaultSize;
        [Range(PlasmaShotEffect.MinSpeed, PlasmaShotEffect.MaxSpeed)] public float plasmaSpeed = PlasmaShotEffect.DefaultSpeed;
        [Range(LaserBoltEffect.MinLength, LaserBoltEffect.MaxLength)] public float laserLength = LaserBoltEffect.DefaultLength;
        [Range(EnergyDiscEffect.MinRadius, EnergyDiscEffect.MaxRadius)] public float discRadius = EnergyDiscEffect.DefaultRadius;
        [Range(EnergyDiscEffect.MinTeeth, EnergyDiscEffect.MaxTeeth)] public int discTeeth = EnergyDiscEffect.DefaultTeeth;
        [Range(EnergyDiscEffect.MinSpeed, EnergyDiscEffect.MaxSpeed)] public float discSpeed = EnergyDiscEffect.DefaultSpeed;
        [Range(0, 16)] public float spin = 3.5f;
        [Range(0, 180)] public int trailRate = 68;
        public string text;
        public string title;
        public string label;
        public int comboCount = 5;
        public bool dripSource = true;
        public bool splashStone = true;
        [Range(PortalEffect.MinWidth, PortalEffect.MaxWidth)] public float arcanePortalWidth = PortalEffect.DefaultWidth;
        [Range(PortalEffect.MinHeight, PortalEffect.MaxHeight)] public float arcanePortalHeight = PortalEffect.DefaultHeight;
        [Range(EyeballEffect.MinHover, EyeballEffect.MaxHover)] public float eyeballHover = EyeballEffect.DefaultHover;
        public bool skullFloor = true;
        [Range(FlyingSkullEffect.MinHover, FlyingSkullEffect.MaxHover)] public float skullHover = FlyingSkullEffect.DefaultHover;
        [Range(GhostEffect.MinHover, GhostEffect.MaxHover)] public float ghostHover = GhostEffect.DefaultHover;
        [Range(SlimeEffect.MinHop, SlimeEffect.MaxHop)] public float slimeHop = SlimeEffect.DefaultHop;
        [Range(WispEffect.MinHover, WispEffect.MaxHover)] public float wispHover = WispEffect.DefaultHover;
        [Range(BoulderEffect.MinRadius, BoulderEffect.MaxRadius)] public float boulderRadius = BoulderEffect.DefaultRadius;
        [Range(PoisonCloudEffect.MinSpread, PoisonCloudEffect.MaxSpread)] public float poisonSpread = PoisonCloudEffect.DefaultSpread;
        [Range(ThornsEffect.MinCount, ThornsEffect.MaxCount)] public int thornCount = ThornsEffect.DefaultCount;
        [Range(ChestOpenEffect.MinCount, ChestOpenEffect.MaxCount)] public int chestCoins = ChestOpenEffect.DefaultCount;
        [Range(ToxicPuddleEffect.MinHalfWidth, ToxicPuddleEffect.MaxHalfWidth)] public float puddleHalfWidth = ToxicPuddleEffect.DefaultHalfWidth;
        [Range(0, RainEffect.MaxDensity)] public float rainDensity = RainEffect.DefaultDensity;
        [Range(WaterfallEffect.MinHeight, WaterfallEffect.MaxHeight)] public int waterfallHeight = WaterfallEffect.DefaultHeight;
        [Range(WaterfallEffect.MinHalfWidth, WaterfallEffect.MaxHalfWidth)] public int waterfallHalfWidth = WaterfallEffect.DefaultHalfWidth;
        public bool waterfallLedge = true;
        [Range(WaterOrbEffect.MinRadius, WaterOrbEffect.MaxRadius)] public float waterOrbRadius = WaterOrbEffect.DefaultRadius;
        [Range(WaterJetEffect.MinLength, WaterJetEffect.MaxLength)] public float waterJetLength = WaterJetEffect.DefaultLength;
        [Range(0, 1)] public float healthFrom = 0.8f;
        [Range(0, 1)] public float healthTo = 0.45f;
        [Range(1, 3)] public int countdownFrom = 3;
        [Range(ThunderclapEffect.MinReach, IceSpikesEffect.MaxReach)] public float reach = FrostNovaEffect.DefaultReach;
        [ColorUsage(false)] public Color stone = new Color32(0x5b, 0x50, 0x79, 255);
        [ColorUsage(false)] public Color speckle = new Color32(0x9a, 0x6a, 0x52, 255);
        [ColorUsage(false)] public Color outline = new Color32(0x2a, 0x0a, 0x08, 255);
        [Range(CannonShotEffect.MinHeight, SignalFlareEffect.MaxHeight)] public float height = IceSpikesEffect.DefaultHeight;
        [Range(1, ImpactFrameEffect.MaxLines)] public int lines = ImpactFrameEffect.DefaultLines;
        [Range(1, SnowflakeBurstEffect.MaxCount)] public int flakeCount = SnowflakeBurstEffect.DefaultCount;
        [Range(1, CoinDropEffect.MaxCount)] public int coinCount = CoinDropEffect.DefaultCount;
        [Range(1, CoinCollectEffect.MaxCoins)] public int collectCount = 10;
        public int startCount = 12;
        [Range(0, DisintegrateEffect.MaxWind)] public float windStrength = 1;
        [Range(1, PlasmaBallEffect.MaxTendrils)] public int tendrils = PlasmaBallEffect.DefaultTendrils;
        [Range(IceLanceEffect.MinLength, IceLanceEffect.MaxLength)] public float lanceLength = IceLanceEffect.DefaultLength;
        [Range(WhipCrackEffect.MinLength, WhipCrackEffect.MaxLength)] public float whipLength = WhipCrackEffect.DefaultLength;
        [Range(FrostBreathEffect.MinSpread, FrostBreathEffect.MaxSpread)] public float frostSpread = FrostBreathEffect.DefaultSpread;
        [Range(FrostBreathEffect.MinPower, FrostBreathEffect.MaxPower)] public float frostPower = FrostBreathEffect.DefaultPower;

        public PixelFxSettings Copy()
        {
            var copy = (PixelFxSettings)MemberwiseClone();
            if (parameters != null) copy.parameters = (Value[])parameters.Clone();
            copy.palette = palette == null ? null : (Color[])palette.Clone();
            copy.sparkPalette = sparkPalette == null ? null : (Color[])sparkPalette.Clone();
            copy.impactPalette = impactPalette == null ? null : (Color[])impactPalette.Clone();
            copy.glowPalette = glowPalette == null ? null : (Color[])glowPalette.Clone();
            copy.cloudPalette = cloudPalette == null ? null : (Color[])cloudPalette.Clone();
            copy.rainPalette = rainPalette == null ? null : (Color[])rainPalette.Clone();
            copy.copperPalette = copperPalette == null ? null : (Color[])copperPalette.Clone();
            copy.steelPalette = steelPalette == null ? null : (Color[])steelPalette.Clone();
            copy.paintPalette = paintPalette == null ? null : (Color[])paintPalette.Clone();
            copy.stonePalette = stonePalette == null ? null : (Color[])stonePalette.Clone();
            copy.woodPalette = woodPalette == null ? null : (Color[])woodPalette.Clone();
            return copy;
        }
    }

    [Serializable]
    internal struct PixelFxPlacement
    {
        public Vector3 position;
        public Vector3 rotation;
        public Vector3 scale;

        internal PixelFxPlacement(Vector3 position, Vector3 rotation, Vector3 scale)
        {
            this.position = position;
            this.rotation = rotation;
            this.scale = scale;
        }

        internal void ApplyTo(Transform target)
        {
            target.SetLocalPositionAndRotation(position, Quaternion.Euler(rotation));
            target.localScale = scale;
        }
    }

    public sealed class PixelFxVariant : ScriptableObject
    {
        [SerializeField] private string effectId;
        [SerializeField] private PixelFxSettings settings;
        [SerializeField, HideInInspector] private bool useLibraryDefaults;
        [SerializeField] private bool includeTransform;
        [SerializeField] private PixelFxPlacement placement = new PixelFxPlacement(Vector3.zero, Vector3.zero, Vector3.one);

        public string EffectId => effectId;
        internal bool UseLibraryDefaults => useLibraryDefaults;

        public PixelFxSettings Settings
        {
            get
            {
                var definition = PixelFxLibrary.Get(effectId);
                if (useLibraryDefaults || settings == null) return definition.Defaults();
                var copy = settings.Copy();
                if (definition.IsOriginal) copy.ResolveParameters(definition.Parameters);
                return copy;
            }
        }

        internal void ConfigureDefault(string id)
        {
            effectId = PixelFxLibrary.Get(id).Id;
            useLibraryDefaults = true;
        }
        internal PixelFxPlacement? Placement => !useLibraryDefaults && includeTransform ? placement : null;

        public void Configure(string id, PixelFxSettings values)
        {
            var definition = PixelFxLibrary.Get(id);
            effectId = definition.Id;
            settings = (values ?? definition.Defaults()).Copy();
            useLibraryDefaults = false;
        }

        internal void Configure(string id, PixelFxSettings values, PixelFxPlacement? transform)
        {
            Configure(id, values);
            includeTransform = transform.HasValue;
            placement = transform ?? new PixelFxPlacement(Vector3.zero, Vector3.zero, Vector3.one);
        }
    }
}
