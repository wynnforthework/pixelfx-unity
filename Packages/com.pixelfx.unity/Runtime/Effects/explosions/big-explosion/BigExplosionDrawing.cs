using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/big-explosion.js and explosions/_lib.js.
    // Adapted from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BigExplosionDrawing
    {
        private const double WarmLife = 0.8, WhiteLife = 0.1, FlashLife = 0.06, OuterLife = 0.36, InnerLife = 0.24;

        private struct Beat
        {
            internal double Warm, WhiteLight, Flash, OuterRing, InnerRing;
        }

        private readonly Beat[] beats = new Beat[BigExplosionEffect.Blasts.Length];
        private readonly SmallExplosionEffect.Stone stone;
        private readonly uint[] palette, heat;
        private readonly uint warm;
        private double time;
        private int count;

        internal BigExplosionDrawing(uint[] palette, uint[] fire, SmallExplosionEffect.Stone stone)
        {
            this.palette = palette;
            this.stone = stone;
            warm = Mix(palette[3], palette[6], 0.45);
            heat = ExplosionDrawing.HeatRamp(fire);
        }

        internal void Reset()
        {
            time = 0;
            count = 0;
        }

        internal void Step()
        {
            // A blast starts on the first step that reaches its cue and loses one tick immediately.
            const double dt = ImpactParticles.Step;
            time += dt;
            while (count < beats.Length && time >= BigExplosionEffect.Blasts[count].Time)
                beats[count++] = new Beat
                {
                    Warm = WarmLife, WhiteLight = WhiteLife, Flash = FlashLife,
                    OuterRing = OuterLife, InnerRing = InnerLife
                };

            for (int i = 0; i < count; i++)
            {
                ref var beat = ref beats[i];
                beat.Warm -= dt;
                beat.WhiteLight -= dt;
                beat.Flash -= dt;
                beat.OuterRing -= dt;
                beat.InnerRing -= dt;
            }
        }

        internal void DrawBack(PixelPainter p, double t)
        {
            double u = Min(1, Max(0, (t - 5.6) / 1.3));
            ExplosionDrawing.Scorch(p, heat, t, 52, 3.4, 1 - u * u * (3 - 2 * u));
            ExplosionDrawing.Wave(p, palette, t / 0.6, 132, 6, stone.Body, stone.Light, true);
        }

        internal void DrawDome(PixelPainter p, double t)
        {
            ExplosionDrawing.Wave(p, palette, t / 0.6, 132, 6, stone.Body, stone.Light, false);
            if (t >= 0.11) return;
            double radius = t < 0.04 ? 44 : 38 - (t - 0.04) * 120;
            double k = t < 0.04 ? 1 : 1 - (t - 0.04) / 0.07;
            // Upstream each() includes row ceil(0.5), whose pixel center is at y = 1.5.
            p.Shade(-radius - 1.5, -radius - 1.5, radius + 1.5, 1.5,
                (radius, k, palette), static (x, y, s) =>
                {
                    double d = Sqrt(x * x + y * y) / s.radius;
                    if (d > 1 + 1.4 / s.radius) return default;
                    if (d > 1) return (s.palette[2], 1);
                    if (d > 0.8) return (s.palette[s.k > 0.45 ? 6 : 5], 1);
                    return (s.k > (d > 0.5 ? 0.45 : 0.2) ? White : s.palette[6], 1);
                });
            if (t < 0.04) p.Glow(0, -30, 68, White, 0.6);
        }

        internal void DrawFront(PixelPainter p, double t, double hot)
        {
            if (t < 0.24) ExplosionDrawing.Flare(p, palette, -14, 70, 1 - t / 0.24);
            if (t < 0.5) Shell(p, t / 0.5);

            // Only the two airborne blasts have a circular flash and a pair of expanding rings.
            for (int i = 1; i < count; i++)
            {
                if (beats[i].Flash <= 0) continue;
                var blast = BigExplosionEffect.Blasts[i];
                double k = beats[i].Flash / FlashLife, radius = blast.Radius * 1.05 * (0.8 + 0.2 * k);
                p.Circle(blast.X, blast.Y, radius + 1.2, palette[2]);
                p.Circle(blast.X, blast.Y, radius, palette[k > 0.45 ? 6 : 5]);
                p.Circle(blast.X, blast.Y, radius * 0.6, k > 0.45 ? White : palette[6]);
            }
            for (int i = 1; i < count; i++)
            {
                var blast = BigExplosionEffect.Blasts[i];
                AirRing(p, blast.X, blast.Y, blast.Radius * 0.45, blast.Radius * 2.7, 3, palette[5], beats[i].OuterRing / OuterLife);
                AirRing(p, blast.X, blast.Y, blast.Radius * 0.3, blast.Radius * 1.6, 1.8, palette[3], beats[i].InnerRing / InnerLife);
            }

            double flash = Max(0, 1 - t / 0.9);
            ExplosionDrawing.FloorLight(p, palette[3], 150, 22, 0.24 * hot + 0.5 * flash * flash);
            for (int i = 0; i < count; i++)
            {
                var blast = BigExplosionEffect.Blasts[i];
                double k = beats[i].Warm / WarmLife;
                if (k > 0)
                    p.Glow(blast.X, i == 0 ? blast.Y - 24 : blast.Y, (i == 0 ? 72 : blast.Radius * 3.4) * (0.55 + 0.45 * k),
                        warm, 0.6 * blast.Power * k * k);
                k = beats[i].WhiteLight / WhiteLife;
                if (k > 0)
                    p.Glow(blast.X, i == 0 ? blast.Y - 12 : blast.Y, (i == 0 ? 44 : blast.Radius * 1.6) * (0.55 + 0.45 * k),
                        White, 0.6 * k * k);
            }
        }

        private void Shell(PixelPainter p, double u)
        {
            double radius = 34 + 80 * (1 - Pow(1 - u, 3));
            Ring(p, 0, 0, radius, Max(1, 3 * (1 - u) + 0.5), palette[u < 0.3 ? 6 : u < 0.6 ? 5 : 3],
                Min(1, (1 - u) * 1.6), true);
            double glow = 0.35 * (1 - u);
            if (glow <= 0.004) return;
            int extent = (int)Ceiling(radius + 6);
            for (int y = -extent; y <= 1; y++)
            for (int x = -extent; x < extent; x++)
            {
                double dx = x + 0.5, dy = y + 0.5;
                double falloff = 1 - Abs(Sqrt(dx * dx + dy * dy) - radius) / 6;
                if (falloff > 0) p.Light(x, y, palette[4], falloff * falloff * glow);
            }
        }

        private static void AirRing(PixelPainter p, double x, double y, double from, double to, double width, uint ink, double k)
        {
            if (k <= 0) return;
            double radius = from + (to - from) * (1 - Pow(k, 3));
            Ring(p, x, y, radius, Max(1, width * k + 0.4), ink, Min(1, k * 1.6), false);
        }

        private static void Ring(PixelPainter p, double cx, double cy, double radius, double width, uint ink, double alpha, bool half)
        {
            double inner = Max(0, radius - width);
            p.Shade(cx - radius, cy - radius, cx + radius, half ? cy : cy + radius,
                (cx, cy, inner: inner * inner, outer: radius * radius, ink, alpha), static (x, y, s) =>
                {
                    double dx = x - s.cx, dy = y - s.cy, d = dx * dx + dy * dy;
                    return d >= s.inner && d <= s.outer ? (s.ink, s.alpha) : default;
                });
        }
    }
}
