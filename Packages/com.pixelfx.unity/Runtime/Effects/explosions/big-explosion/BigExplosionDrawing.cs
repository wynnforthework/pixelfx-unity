using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/big-explosion.js and explosions/_lib.js.
    // Adapted from Sprite Fusion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal sealed class BigExplosionDrawing
    {
        private static readonly uint Soot = Hex(0x0d0a12), SootEdge = Hex(0x17121d);
        private const double WarmLife = 0.8, WhiteLife = 0.1, FlashLife = 0.06, OuterLife = 0.36, InnerLife = 0.24;

        private struct Beat
        {
            internal double Warm, WhiteLight, Flash, OuterRing, InnerRing;
        }

        private readonly Beat[] beats = new Beat[BigExplosionEffect.Blasts.Length];
        private readonly SmallExplosionEffect.Stone stone;
        private readonly uint[] palette, heat = new uint[10];
        private readonly uint warm;
        private double time;
        private int count;

        internal BigExplosionDrawing(uint[] palette, uint[] fire, SmallExplosionEffect.Stone stone)
        {
            this.palette = palette;
            this.stone = stone;
            warm = Mix(palette[3], palette[6], 0.45);
            System.Array.Copy(fire, heat, 8);
            heat[8] = Mix(fire[8], Soot, 0.3);
            heat[9] = Mix(fire[8], Soot, 0.65);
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
            Scorch(p, t);
            Wave(p, t, true);
        }

        internal void DrawDome(PixelPainter p, double t)
        {
            Wave(p, t, false);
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
            if (t < 0.24) Flare(p, 1 - t / 0.24);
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
            FloorLight(p, 0.24 * hot + 0.5 * flash * flash);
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

        private void Scorch(PixelPainter p, double t)
        {
            if (t <= 0 || t >= 6.9) return;
            double u = Max(0, (t - 5.6) / 1.3), fade = 1 - u * u * (3 - 2 * u);
            double radius = 52 * Min(1, t / 0.08);
            double cooling = Pow(Max(0, 1 - t / 3.4), 1.4), cracks = Pow(Max(0, 1 - t / 6.8), 1.2);
            for (int y = 0; y < 3; y++)
            for (int x = (int)Floor(-radius); x <= Ceiling(radius); x++)
            {
                double dx = (x + 0.5) / radius, dy = (y + 0.5) / 4.5;
                double d = Sqrt(dx * dx + dy * dy);
                if (d > 1) continue;
                double noise = PixelFxRandom.At(x * 31 + y, 3);
                double temperature = cooling * (1.25 - d) - noise * 0.35;
                double crack = noise > 0.88 && d < 0.85 ? cracks * (1.15 - d) * 0.8 : 0;
                double intensity = Max(temperature, crack);
                if (intensity > 0.06)
                {
                    uint ink = heat[(int)Floor((1 - Min(1, intensity)) * (heat.Length - 1))];
                    p.Dot(x, y, ink, fade);
                    if ((x & 3) == 0 || crack > temperature) p.Glow(x + 0.5, y, 6, ink, 0.18 * intensity * fade);
                }
                else
                    p.Dot(x, y, d < 0.5 ? Soot : SootEdge, (d < 0.95 - noise * 0.3 ? 1 : 1 - d) * fade);
            }
        }

        private void Wave(PixelPainter p, double t, bool back)
        {
            double k = t / 0.6;
            if (k <= 0 || k >= 1) return;
            double radius = 132 * (1 - Pow(1 - k, 3)), thickness = Max(1, 6 * (1 - k));
            int samples = (int)Ceiling(radius * (2 * PI) * 1.2);
            for (int i = 0; i < samples; i++)
            {
                double angle = i / (double)samples * (2 * PI), y = Sin(angle), x = Cos(angle);
                if ((y < 0) != back) continue;
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness, r = radius - offset;
                    uint ink = u < 0.15 ? palette[6] : u < 0.4 ? palette[3] : u < 0.7 ? stone.Light : stone.Body;
                    p.Dot(x * r, 0.5 + y * r * 0.16, ink, (1.15 - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        private void Flare(PixelPainter p, double k)
        {
            double length = 70 * Pow(k, 1.4);
            if (length < 1) return;
            for (int i = 0; i < 8; i++)
            {
                double angle = i * PI / 4, dx = Cos(angle), dy = Sin(angle);
                double extent = length * (i % 4 == 0 ? 1 : i % 2 == 0 ? 0.6 : 0.3);
                for (double d = 0; d <= extent; d += 0.5)
                {
                    double u = d / extent;
                    p.Dot(dx * d, -14 + dy * d, u < 0.35 ? White : u < 0.7 ? palette[6] : palette[5],
                        u < 0.6 ? 1 : k * 1.5 * (1 - u) + 0.2);
                }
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

        private void FloorLight(PixelPainter p, double strength)
        {
            if (strength <= 0.004) return;
            for (int y = -21; y < 23; y++)
            for (int x = -150; x < 150; x++)
            {
                double dx = (x + 0.5) / 150, dy = (y - 0.5) / 22, d = dx * dx + dy * dy;
                if (d >= 1) continue;
                double f = 1 - Sqrt(d);
                p.Light(x, y, palette[3], f * f * strength);
            }
        }
    }
}
