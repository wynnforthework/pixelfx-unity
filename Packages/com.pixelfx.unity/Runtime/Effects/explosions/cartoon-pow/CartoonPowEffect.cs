using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/cartoon-pow.js. See NOTICE.txt.
    internal sealed partial class CartoonPowEffect : ExplosionParticles
    {
        internal const int Width = 184, Height = 144, OriginX = 92, OriginY = 72;
        internal const float Duration = 1.05f;
        internal const string DefaultText = "POW!";
        private const double Slam = 0.05, Exit = 0.66, End = 0.8;
        private const int Points = 14 * 2;

        private readonly PixelPainter painter;
        private readonly uint[] colors;
        private readonly double[] spikes = new double[Points], radii = new double[Points];
        private readonly (double X, double Y, double Radius, double Length, double Delay)[] lines =
            new (double, double, double, double, double)[16];
        private readonly bool full;
        private bool burst, popped;

        private CartoonPowEffect(PixelFxTimeline timeline, uint[] palette)
            : base(timeline.Settings.seed, default, 0, (palette[6], palette[5], palette[4], palette[3]), hasGround: false)
        {
            colors = palette;
            painter = new PixelPainter(Width, Height, OriginX, OriginY) { LightStrength = timeline.Settings.glow };
            full = timeline.Quality == PixelFxQuality.Full;
            letters = Layout(timeline.Settings.text ?? DefaultText);
            ResetEmission();
        }

        internal static PixelFxFrameRenderer CreateRenderer(PixelFxTimeline timeline)
        {
            var effect = new CartoonPowEffect(timeline, Array.ConvertAll(timeline.Settings.palette, c => Hex(PixelFxLibrary.Pack(c))));
            return (pixels, _, sample, _) => effect.Render(pixels, sample);
        }

        protected override void ResetEmission()
        {
            burst = popped = false;
            for (int i = 0; i < Points; i++)
            {
                spikes[i] = i % 2 == 0 ? random.Range(0.85, 1.05) : random.Range(0.5, 0.6);
                random.Range(0, 100); // Upstream also samples an unused jitter value for each point.
            }
            for (int i = 0; i < lines.Length; i++)
            {
                double angle = (i + random.Range(0.2, 0.8)) / lines.Length * Tau;
                lines[i] = (Cos(angle), Sin(angle) * 0.82, random.Range(0.92, 1.08),
                    random.Range(10, 17), random.Range(0, 0.06));
            }
        }

        protected override void Emit()
        {
            if (!full) return;
            if (!burst && time >= Slam)
            {
                burst = true;
                for (int i = 0; i < 22; i++)
                {
                    double angle = random.Range(0, Tau), speed = random.Range(180, 360);
                    double x = Cos(angle), y = Sin(angle);
                    Spawn(Kind.Spark, x * 14, y * 10, x * speed, y * speed, random.Range(0.12, 0.3));
                }
            }
            if (!popped && time >= Exit)
            {
                popped = true;
                for (int i = 0; i < 14; i++)
                {
                    double angle = random.Range(0, Tau), speed = random.Range(60, 150);
                    double x = Cos(angle), y = Sin(angle);
                    Spawn(Kind.Star, x * 26, y * 18, x * speed, y * speed, random.Range(0.25, 0.42),
                        colors[6 - (int)random.Range(0, 3)], random.Range(1.2, 2.4));
                }
            }
        }

        protected override void AfterParticles() => Cull(3 - OriginX, 3 - OriginY, Width - OriginX - 3, Height - OriginY - 3);

        private void Render(byte[] pixels, double sample)
        {
            Advance(sample);
            painter.Clear();
            double shake = Max(0, 1 - time / 0.3) * 2.2;
            int sx = Round(Sin(time * 97) * shake), sy = Round(Cos(time * 83) * shake);
            double size = BurstScale();
            if (size > 0.02) DrawBurst(sx, sy, size);
            DrawImpact();
            DrawWord(sx, sy);
            if (full) DrawParticles(painter);
            if (time > Slam && time < Slam + 0.12)
                ExplosionDrawing.Sparkle(painter, sx + 34, sy - 22, 6 * (1 - (time - Slam) / 0.12), colors[6], colors[5], 0.6);
            painter.FadeLightEdges();
            painter.Composite(pixels, true, false);
        }

        private static double OutCubic(double t) => 1 - Pow(1 - t, 3);

        private double BurstScale()
        {
            if (time < Slam) return 0.25 + 0.95 * OutCubic(time / Slam);
            if (time < Exit) return 1 + 0.18 * Exp(-(time - Slam) * 18) * Cos((time - Slam) * 40);
            double t = Min(1, (time - Exit) / (End - Exit));
            return 1 - (3 * t * t * t - 2 * t * t);
        }

        private void DrawBurst(int sx, int sy, double size)
        {
            int boil = (int)Floor(time * 12);
            for (int i = 0; i < Points; i++)
                radii[i] = spikes[i] * (1 + (PixelFxRandom.At(i, boil, 7) - 0.5) * 0.08);

            double outer = 50 * size, angle = -0.1 + Max(0, time - Exit) * 3;
            // The JS painter visits both endpoint cells, including the one at ceil(max).
            double extent = Ceiling(outer + 4);
            painter.Shade(sx - extent, sy - extent, sx + extent + 1, sy + extent + 1,
                (Effect: this, sx, sy, outer, angle), static (x, y, s) =>
                    (s.Effect.BurstInk(x, y, x - s.sx, (y - s.sy) / 0.82, s.outer, s.angle), 1));
            painter.Glow(sx, sy, outer * 1.3, colors[5], 0.3 * Min(1, size));
        }

        private uint BurstInk(double x, double y, double dx, double dy, double outer, double angle)
        {
            double u = (Atan2(dy, dx) - angle) / Tau;
            u = (u - Floor(u)) * Points;
            int i = (int)u;
            double radius = radii[i] + (radii[(i + 1) % Points] - radii[i]) * (u - i);
            double edge = Sqrt(dx * dx + dy * dy) / radius;
            if (edge > outer + 2.5) return 0;
            if (edge > outer) return colors[0];
            if (edge > outer * 0.66 + 2)
            {
                bool dot = dx * 0.6 + dy * 0.8 > outer * 0.25 && (int)Floor(x) % 4 == 0 && (int)Floor(y) % 2 == 0;
                return colors[dot ? 4 : 5];
            }
            if (edge > outer * 0.66) return colors[0];
            return colors[edge > outer * 0.44 ? 3 : 4];
        }

        private void DrawImpact()
        {
            foreach (var line in lines)
            {
                double u = (time - Slam - line.Delay) / 0.32;
                if (u <= 0 || u >= 1) continue;
                double start = (46 + 22 * OutCubic(u)) * line.Radius;
                double end = start + line.Length * 0.7 * (1 - u);
                painter.Line(line.X * start, line.Y * start, line.X * end, line.Y * end,
                    colors[5], static (v, yellow) => (v < 0.5 ? White : yellow, 1));
            }
            double ring = (time - Slam) / 0.24;
            if (ring > 0 && ring < 1)
                ExplosionDrawing.Ring(painter, 30 + 34 * OutCubic(ring), Max(1, 2.5 * (1 - ring)),
                    ring < 0.4 ? White : colors[5], 1.1 - ring);
        }
    }
}
