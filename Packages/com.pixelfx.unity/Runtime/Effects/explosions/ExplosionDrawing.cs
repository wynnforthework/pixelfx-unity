using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 explosions/_lib.js and core drawing primitives.
    // Sprite Fusion explosion, MIT License, Copyright (c) 2026 Hugo Duprez. See NOTICE.txt.
    internal static class ExplosionDrawing
    {
        private static readonly uint Soot = Hex(0x0d0a12), SootEdge = Hex(0x17121d);

        internal static uint[] FireRamp(uint[] palette) => new[] { palette[7], palette[6], palette[5],
            palette[4], palette[3], palette[2], palette[1], Mix(palette[1], palette[0], 0.5), palette[0] };

        internal static uint[] HeatRamp(uint[] fire)
        {
            var heat = new uint[10];
            System.Array.Copy(fire, heat, 8);
            heat[8] = Mix(fire[8], Soot, 0.3);
            heat[9] = Mix(fire[8], Soot, 0.65);
            return heat;
        }

        internal static void Scorch(PixelPainter p, uint[] heat, double t, double size, double cool, double fade, int rows = 3)
        {
            if (t <= 0 || fade <= 0) return;
            double radius = size * Min(1, t / 0.08);
            double cooling = Pow(Max(0, 1 - t / cool), 1.4), cracks = Pow(Max(0, 1 - t / (2 * cool)), 1.2);
            for (int y = 0; y < rows; y++)
            for (int x = (int)Floor(-radius); x <= Ceiling(radius); x++)
            {
                double dx = (x + 0.5) / radius, dy = (y + 0.5) / (rows + 1.5);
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

        internal static void Dome(PixelPainter p, uint[] palette, double radius, double k)
        {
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
        }

        internal static void Wave(PixelPainter p, uint[] palette, double k, double size, double width, uint body, uint light, bool back) =>
            Wave(p, k, size, width, (body, light, palette[3], palette[6]), 1.15, back);

        internal static void Wave(PixelPainter p, double k, double size, double width,
            (uint Body, uint Light, uint Warm, uint Crest) colors, double opacity, bool back, double centerX = 0, double initialRadius = 0)
        {
            if (k < 0 || (k == 0 && initialRadius == 0) || k >= 1) return;
            double radius = initialRadius + size * (1 - Pow(1 - k, 3)), thickness = Max(1, width * (1 - k));
            int samples = (int)Ceiling(radius * (2 * PI) * 1.2);
            for (int i = 0; i < samples; i++)
            {
                double angle = i / (double)samples * (2 * PI), y = Sin(angle), x = Cos(angle);
                if ((y < 0) != back) continue;
                for (double offset = thickness; offset >= 0; offset -= 0.5)
                {
                    double u = offset / thickness, r = radius - offset;
                    uint ink = u < 0.15 ? colors.Crest : u < 0.4 ? colors.Warm : u < 0.7 ? colors.Light : colors.Body;
                    p.Dot(centerX + x * r, 0.5 + y * r * 0.16, ink, (opacity - k) * (u < 0.4 ? 1.2 : 1.15 - u));
                }
            }
        }

        internal static void Ring(PixelPainter painter, double radius, double width, uint ink, double alpha)
        {
            double inner = Max(0, radius - width);
            painter.Shade(-radius, -radius, radius, radius,
                (low: inner * inner, high: radius * radius, ink, alpha), static (x, y, s) =>
                {
                    double d = x * x + y * y;
                    return d >= s.low && d <= s.high ? (s.ink, s.alpha) : default;
                });
        }

        internal static void Sparkle(PixelPainter p, double x, double y, double arm, uint ink, uint tip, double strength)
        {
            int n = (int)Floor(arm + 0.5);
            if (n < 1) return;
            double cx = Floor(x), cy = Floor(y);
            for (int d = 1; d <= n; d++)
            {
                uint c = d > n * 0.6 ? tip : ink;
                p.Dot(cx - d, cy, c);
                p.Dot(cx + d, cy, c);
                p.Dot(cx, cy - d, c);
                p.Dot(cx, cy + d, c);
            }
            for (int d = 1; d <= 2 && n >= 3 * d; d++)
            {
                uint c = d == 1 ? ink : tip;
                p.Dot(cx - d, cy - d, c);
                p.Dot(cx + d, cy - d, c);
                p.Dot(cx - d, cy + d, c);
                p.Dot(cx + d, cy + d, c);
            }
            p.Dot(cx, cy, White);
            p.Glow(x, y, 4 + n * 2, ink, strength);
        }

        internal static void Flare(PixelPainter p, uint[] palette, double y, double size, double k, double centerX = 0) =>
            Flare(p, centerX, y, size * Pow(k, 1.4), k, palette[6], palette[5]);

        internal static void Flare(PixelPainter p, double centerX, double y, double length, double k, uint bright, uint dim)
        {
            if (length < 1) return;
            for (int i = 0; i < 8; i++)
            {
                double angle = i * PI / 4, dx = Cos(angle), dy = Sin(angle);
                double extent = length * (i % 4 == 0 ? 1 : i % 2 == 0 ? 0.6 : 0.3);
                for (double d = 0; d <= extent; d += 0.5)
                {
                    double u = d / extent;
                    p.Dot(centerX + dx * d, y + dy * d, u < 0.35 ? White : u < 0.7 ? bright : dim,
                        u < 0.6 ? 1 : k * 1.5 * (1 - u) + 0.2);
                }
            }
        }

        internal static void FloorLight(PixelPainter p, uint color, int radiusX, int radiusY, double strength, double centerX = 0)
        {
            if (strength <= 0.004) return;
            for (int y = 1 - radiusY; y < 1 + radiusY; y++)
            for (int x = (int)Floor(centerX - radiusX); x < centerX + radiusX; x++)
            {
                double dx = (x + 0.5 - centerX) / radiusX, dy = (y - 0.5) / radiusY, d = dx * dx + dy * dy;
                if (d >= 1) continue;
                double f = 1 - Sqrt(d);
                p.Light(x, y, color, f * f * strength);
            }
        }
    }
}
