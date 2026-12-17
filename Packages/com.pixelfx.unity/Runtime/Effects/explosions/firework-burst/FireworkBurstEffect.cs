using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/firework-burst.js. Sparkles and flare adapted
    // from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed partial class FireworkBurstEffect : ExplosionParticles
    {
        internal const int Width = 240, Height = 248, OriginX = 120, OriginY = 100;
        internal const float Duration = 3.6f;
        private const double Rise = 0.42;
        private static readonly uint[] Gold =
        {
            Hex(0x4a2c08), Hex(0x86520c), Hex(0xc48412), Hex(0xf0b424), Hex(0xffe066), Hex(0xfff6c4), White
        };
        private static readonly uint Vapour = Hex(0x4a4458);
        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly bool full;
        private bool burst;
        private double skyLife, flashLife;

        private FireworkBurstEffect(PixelFxTimeline timeline)
            : base(timeline.Settings.seed, default, 0, (Gold[6], Gold[5], Gold[4], Gold[3]), hasGround: false)
        {
            full = timeline.Quality == PixelFxQuality.Full;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            stars = new Star[full ? Outer + Inner : (Outer + 2) / 3 + (Inner + 2) / 3];
            trail = new (double, double)[stars.Length * Samples];
            pops = new Pop[full ? stars.Length * 3 : 0];
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new FireworkBurstEffect(timeline);
            return (pixels, _, sample, _) => effect.Render(pixels, sample, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new FireworkBurstEffect(timeline);
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        protected override void ResetEmission()
        {
            burst = false;
            skyLife = flashLife = 0;
            starCount = popCount = historyCount = 0;
            newest = -1;
        }

        private double ShellY() => 72 * Pow(1 - time / Rise, 3);

        protected override void Emit()
        {
            if (time < Rise)
            {
                double y = ShellY();
                // Simplified consumes the launch samples so its stars keep the same trajectories.
                if (Chance(50 * Step))
                {
                    if (full) Spawn(Kind.Spark, random.Range(-0.5, 0.5), y + 2, random.Range(-25, 25),
                        random.Range(20, 70), random.Range(0.15, 0.35));
                    else SkipSamples(5);
                }
                if (Chance(14 * Step))
                {
                    if (full) Spawn(Kind.Vapour, random.Range(-1, 1), y + 3, random.Range(-3, 3),
                        random.Range(5, 15), random.Range(0.5, 0.8), Vapour, random.Range(1.5, 2.5));
                    else SkipSamples(6);
                }
                return;
            }
            if (!burst)
            {
                burst = true;
                skyLife = 1.5;
                flashLife = 0.07;
                EmitShell(Outer, 236, colors, 1.35, 1.9);
                EmitShell(Inner, 120, Gold, 1, 1.4);
                if (full) EmitCharge();
            }
            AdvanceStars();
            skyLife -= Step;
            flashLife -= Step;
        }

        private void SkipSamples(int count)
        {
            for (int i = 0; i < count; i++) random.Range(0, 1);
        }

        private void EmitCharge()
        {
            for (int i = 0; i < 7; i++)
            {
                double angle = random.Range(0, Tau), distance = random.Range(0, 8);
                Spawn(Kind.Vapour, Cos(angle) * distance, Sin(angle) * distance,
                    Cos(angle) * random.Range(10, 30), Sin(angle) * random.Range(10, 30),
                    random.Range(2.2, 3), Vapour, random.Range(6, 11));
            }
            for (int i = 0; i < 24; i++)
            {
                double angle = random.Range(0, Tau), speed = random.Range(40, 140);
                Spawn(Kind.Spark, 0, 0, Cos(angle) * speed, Sin(angle) * speed, random.Range(0.15, 0.35));
            }
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            if (pass != PixelFxRenderPass.Front && full) DrawParticles(painter, true);
            if (pass != PixelFxRenderPass.Back)
            {
                if (!burst)
                {
                    double y = ShellY();
                    painter.Line(0, y, 0, y + 3 + 6 * (1 - time / Rise), Gold,
                        static (u, ramp) => (ramp[u < 0.3 ? 5 : 3], 1));
                    painter.Dot(0, y, White);
                    painter.Glow(0, y, 7, Gold[4], 0.5);
                }
                else
                {
                    DrawStars();
                    double age = time - Rise;
                    if (age < 0.28) DrawFlare(age / 0.28);
                    if (age < 0.07) painter.Circle(0, 0, 2.6 - age * 20, White);
                }
                if (full) DrawParticles(painter, false);
                if (skyLife > 0)
                {
                    double k = skyLife / 1.5;
                    painter.Glow(0, 0, 110 * (0.55 + 0.45 * k), colors[4], 0.6 * k * k);
                }
                if (flashLife > 0)
                {
                    double k = flashLife / 0.07;
                    painter.Glow(0, 0, 30 * (0.55 + 0.45 * k), White, 0.5 * k * k);
                }
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawFlare(double phase)
        {
            double length = 32 * Pow(1 - phase, 1.3);
            if (length < 1) return;
            for (int i = 0; i < 8; i++)
            {
                bool diagonal = i % 2 == 1;
                double angle = phase * 0.6 + i * Tau / 8, extent = diagonal ? length * 0.42 : length;
                double dx = Cos(angle), dy = Sin(angle);
                for (double d = 0; d <= extent; d += 0.5)
                {
                    double u = d / extent;
                    uint ink = diagonal ? Gold[u < 0.5 ? 5 : 4] : u < 0.3 ? White : colors[u < 0.65 ? 5 : 4];
                    painter.Dot(dx * d, dy * d, ink, u < 0.7 ? 1 : 1 - (u - 0.7) / 0.35);
                }
            }
            painter.Glow(0, 0, 4 + length * 1.2, colors[4], 0.3);
            painter.Glow(0, 0, 2 + length * 0.3, White, 0.25);
        }
    }
}
