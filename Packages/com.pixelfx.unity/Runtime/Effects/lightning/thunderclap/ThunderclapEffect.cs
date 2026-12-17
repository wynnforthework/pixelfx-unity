using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 lightning/thunderclap.js. Bolts, flash, sparks and
    // dust adapted from Sprite Fusion lightning and explosion, MIT, (c) 2026
    // Hugo Duprez. See NOTICE.txt.
    internal sealed partial class ThunderclapEffect : ExplosionParticles
    {
        internal const int Width = 288, Height = 156, OriginX = 144, OriginY = 124;
        internal const float Duration = 1.9f, DefaultReach = 104, MinReach = 32, MaxReach = 120;
        private const double Clap = 0.12, CenterY = -22, WaveDuration = 0.5;
        private static readonly double[] Power = { 1, 0.7, 0.95, 0.5, 0.8, 0.3 };
        private readonly (bool Down, double X, double Y, double Start)[] bolts =
            new (bool, double, double, double)[8];
        private readonly PixelPainter painter = new PixelPainter(Width, Height, OriginX, OriginY);
        private readonly PixelFxTimeline timeline;
        private readonly LightningBolt bolt;
        private readonly uint[] colors;
        private readonly int effectSeed;
        private readonly double reach;

        private ThunderclapEffect(PixelFxTimeline timeline, uint[] sparks)
            : base(timeline.Settings.seed, default, 0, (sparks[0], sparks[1], sparks[2], sparks[3]))
        {
            this.timeline = timeline;
            effectSeed = timeline.Settings.seed;
            reach = timeline.Settings.reach;
            painter.LightStrength = timeline.Settings.glow;
            colors = Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c)));
            bolt = new LightningBolt(painter, colors, Width, Height, OriginX, OriginY);
            for (int i = 0; i < bolts.Length; i++)
            {
                bool down = (i & 1) == 0, left = i % 4 < 2;
                double angle = down ? random.Range(0.35, 0.75) : -random.Range(0.15, 1.2);
                if (left) angle = PI - angle;
                double length = down ? -CenterY / Sin(angle) : random.Range(40, 62);
                bolts[i] = (down, Cos(angle) * length, down ? 0 : CenterY + Sin(angle) * length,
                    Clap + random.Range(0, 0.06));
            }
            if (timeline.Quality == PixelFxQuality.Full) hot = new LightningImpact.HotSparks();
            emissionSeed = random;
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var render = CreateLayerRenderer(timeline);
            return (pixels, stage, sample, strength) => render(pixels, stage, sample, strength, PixelFxRenderPass.Combined);
        }

        internal static PixelFxLayerRenderer CreateLayerRenderer(PixelFxTimeline timeline)
        {
            var effect = new ThunderclapEffect(timeline,
                Array.ConvertAll(timeline.Settings.sparkPalette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _, pass) => effect.Render(pixels, sample, pass);
        }

        private void Render(byte[] pixels, double sample, PixelFxRenderPass pass)
        {
            Advance(sample);
            painter.Clear();
            double age = time - Clap, u = age / WaveDuration;
            if (pass != PixelFxRenderPass.Front)
            {
                double fade = Clamp((time - 1.4) / (1.85 - 1.4), 0, 1);
                foreach (var b in bolts)
                    if (b.Down && time >= b.Start)
                        LightningImpact.Scorch(painter, b.X, 9, Pow(Clamp(1 - (time - b.Start) / 1.1, 0, 1), 1.3),
                            1 - fade * fade * (3 - 2 * fade));
                if (u > 0 && u < 1) DrawGroundRing(u, false);
                if (hot != null) DrawParticles(painter, true);
            }
            if (pass != PixelFxRenderPass.Back)
            {
                if (age >= 0 && age < 0.2) DrawFlash(age);
                DrawBolts();
                if (u > 0 && u < 1)
                {
                    DrawGroundRing(u, true);
                    if (age < 0.26) DrawAirRing(age / 0.26);
                }
                if (age > 0.2 && age < 0.9) DrawResidualArc(age);
                if (hot != null)
                {
                    DrawParticles(painter, false);
                    hot.Draw(painter);
                }
                DrawLights();
            }
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private void DrawFlash(double age)
        {
            if (age < 0.07 && timeline.ActorMask != null &&
                timeline.ActorMask.TryProject(timeline.ActorToSurface, out var projection))
            {
                painter.Shade(-OriginX, -OriginY, Width - OriginX, Height - OriginY,
                    (projection, ink: age < 0.035 ? White : colors[6]), static (x, y, s) =>
                        s.projection.Sample(x, y).a == 0 ? default : (s.ink, 1.0));
            }
            double q = age / 0.2;
            ExplosionDrawing.Flare(painter, colors, CenterY, 44, 1 - q);
            if (q < 0.35) painter.Circle(0, CenterY, 10 * (1 - q * 2) + 2, White);
            painter.Glow(0, CenterY, 44, colors[5], 0.32 * (1 - q));
        }

        private void DrawBolts()
        {
            for (int i = 0; i < bolts.Length; i++)
            {
                var b = bolts[i];
                int frame = (int)Floor((time - b.Start) * 30 + 1e-4);
                if (time < b.Start || frame >= Power.Length) continue;
                var stream = new PixelFxRandom(effectSeed, 3, i, frame >> 1);
                bolt.Zigzag(ref stream, 0, CenterY, b.X, b.Y, 0.25, b.Down ? 0.5 : 0.8);
                double power = Power[frame];
                bolt.Stroke(power, frame == 0 ? 1 : 0.8, frame == 0);
                if (b.Down)
                {
                    painter.Circle(b.X, -1, 3 * power + 1, colors[5]);
                    painter.Dot(b.X, -1, White);
                    painter.Glow(b.X, -3, 20, colors[5], 0.5 * power);
                }
                else if (frame < 2) ExplosionDrawing.Sparkle(painter, b.X, b.Y, 4, colors[6], colors[4], 0.4);
            }
        }

        private double Radius(double u) => 8 + (reach - 8) * (1 - Pow(1 - u, 3));

        private void DrawGroundRing(double u, bool front)
        {
            double radius = Radius(u), thickness = Max(2, 16 * (1 - u));
            int samples = (int)Ceiling(radius * Tau * 1.2);
            for (int j = 0; j < samples; j++)
            {
                double angle = j / (double)samples * Tau, sin = Sin(angle);
                if ((sin >= 0) != front) continue;
                double cos = Cos(angle);
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double v = offset / thickness, r = radius - offset;
                    uint ink = v < 0.15 ? (u < 0.15 ? White : colors[6]) :
                        v < 0.4 ? colors[4] : v < 0.7 ? colors[2] : colors[1];
                    painter.Dot(cos * r, 0.5 + sin * r * 0.18, ink, (1.25 - u) * (v < 0.4 ? 1.2 : 1.15 - v));
                }
            }
            if (!front) return;
            painter.Glow(-radius, -3, 28, colors[4], 0.45 * (1 - u));
            painter.Glow(radius, -3, 28, colors[4], 0.45 * (1 - u));
        }

        private void DrawAirRing(double u)
        {
            double radius = 8 + 60 * (1 - Pow(1 - u, 3)), inner = radius - Max(1, 2 * (1 - u));
            uint ink = colors[u < 0.25 ? 5 : u < 0.6 ? 4 : 3];
            painter.Shade(-radius, CenterY - radius, radius, -1,
                (radius, inner, ink, alpha: 0.85 - 0.85 * u), static (x, y, s) =>
                {
                    double dy = y - CenterY, d2 = x * x + dy * dy;
                    if (d2 > s.radius * s.radius || d2 < s.inner * s.inner) return default;
                    if (CenterY + dy * s.radius / Sqrt(d2) > -1) return default;
                    return (s.ink, s.alpha);
                });
        }

        private void DrawResidualArc(double age)
        {
            var stream = new PixelFxRandom(effectSeed, 9, (int)Floor(time * 30 + 1e-4));
            if (stream.Range(0, 1) >= 0.8) return;
            double x = stream.Range(-14, 14), y = stream.Range(-34, -4);
            double angle = stream.Range(0, Tau), length = stream.Range(6, 13);
            bolt.Zigzag(ref stream, x, y, x + Cos(angle) * length, y + Sin(angle) * length, 0.4, 0.3);
            bolt.Crackle(0.85 * (1 - (age - 0.2) / 0.7) + 0.1, 0.35);
        }
    }
}
