using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 projectiles/_lib.js. Flash and brass adapted from
    // Sprite Fusion muzzle-flash (Hugo Duprez, MIT). Shared by Pistol Shot and SMG Burst.
    internal static class ProjectileMuzzle
    {
        internal static readonly uint[] DefaultSmoke =
        {
            Hex(0x26222e), Hex(0x3b3644), Hex(0x544e5e), Hex(0x6f6979),
            Hex(0x8c8596), Hex(0xaca5b5), Hex(0xcbc4d2)
        };
        internal static readonly uint[] DefaultBrass = { Hex(0x8c5c1c), Hex(0xd9a441), Hex(0xffe39a) };

        internal static UnityEngine.Color[] SmokePalette() => Palette(DefaultSmoke);
        internal static UnityEngine.Color[] BrassPalette() => Palette(DefaultBrass);

        private static UnityEngine.Color[] Palette(uint[] colors) => System.Array.ConvertAll(colors,
            c => (UnityEngine.Color)new UnityEngine.Color32((byte)c, (byte)(c >> 8), (byte)(c >> 16), 255));

        internal static void DrawCasing(PixelPainter painter, uint[] brass, double muzzleY, double time,
            double vx, double vy, double spin, double angle, double fade)
        {
            const double gravity = 850, floor = -0.5;
            double x = -7, y = muzzleY - 1;
            double start = 0, sinceBounce = -1;
            for (int i = 0; i < 6; i++)
            {
                double flight = (-vy + Sqrt(Max(0, vy * vy + 2 * gravity * (floor - y)))) / gravity;
                double elapsed = time - start;
                if (elapsed < flight)
                {
                    x += vx * elapsed;
                    y = y + vy * elapsed + 0.5 * gravity * elapsed * elapsed;
                    angle += spin * elapsed;
                    break;
                }
                x += vx * flight;
                angle += spin * flight;
                start += flight;
                sinceBounce = time - start;
                y = floor;
                double rebound = (vy + gravity * flight) * 0.42;
                if (rebound < 45)
                {
                    x += vx * 0.6 * ((1 - Exp(-7 * sinceBounce)) / 7);
                    angle = Floor(angle / PI + 0.5) * PI;
                    break;
                }
                vy = -rebound;
                vx *= 0.55;
                spin *= 0.6;
            }

            y -= 0.5;
            double ca = Cos(angle), sa = Sin(angle);
            painter.Dot(x - ca, y - sa, brass[0], fade);
            painter.Dot(x, y, brass[1], fade);
            painter.Dot(x + ca, y + sa, brass[2], fade);
            if (sinceBounce < 0 || sinceBounce >= 0.07) return;
            painter.Dot(x + ca * 0.5, y - 1, White);
            painter.Glow(x, y, 5, brass[2], 0.55 * (1 - sinceBounce / 0.07));
        }

        // Both flash poses start from a copy of the same random stream.
        // A skipped backward ray on the second frame also skips its offset draw.
        internal sealed class Flash
        {
            private readonly (double Offset, double Cosine, double Sine, double Length, double Width, double Core)[] lobes =
                new (double, double, double, double, double, double)[8];
            private readonly bool first;
            private readonly double muzzleY, size;
            private double extent;
            private int count;

            internal Flash(PixelFxRandom rng, bool first, double muzzleY, double size, bool smg)
            {
                this.muzzleY = muzzleY;
                this.first = first;
                this.size = size;
                Add(0.5, rng.Range(-0.08, 0.08), rng.Range(5.5, 8), rng.Range(2.1, 2.6), 0.5);
                Add(2, rng.Range(-0.07, 0.07), smg ? rng.Range(12, 21) : rng.Range(15, 22), rng.Range(1, 1.3), 0.35);
                for (int side = -1; side <= 1; side += 2)
                {
                    Ray(side * rng.Range(0.3, 0.8), smg ? rng.Range(6, 11) : rng.Range(7, 12), rng.Range(1.1, 1.5), rng.Range(0, 1) < 0.85);
                    Ray(side * rng.Range(1.15, 1.7), smg ? rng.Range(4, 7.5) : rng.Range(4.5, 8), rng.Range(1, 1.3), rng.Range(0, 1) < 0.6);
                    Ray(side * rng.Range(2, 2.7), smg ? rng.Range(2.5, 5) : rng.Range(3, 5.5), 1, rng.Range(0, 1) < 0.7 && first);
                }

                void Ray(double angle, double length, double width, bool enabled)
                {
                    if (enabled) Add(rng.Range(0.5, 2), angle, length, width, 0.25);
                }
            }

            private void Add(double offset, double angle, double length, double width, double core)
            {
                length *= size;
                width *= size;
                if (!first) { length *= 0.6; width *= 0.72; }
                lobes[count++] = (offset, Cos(angle), Sin(angle), length, width, core * 0.7);
                extent = Max(extent, offset + length + 2);
            }

            internal void Draw(PixelPainter painter, double tilt, uint[] fire, int seed)
            {
                var state = (Flash: this, C: Cos(tilt), S: Sin(tilt), Fire: fire, Seed: seed);
                painter.Shade(-extent, muzzleY - extent, extent, muzzleY + extent, state,
                    static (x, y, q) => (q.Flash.Sample(x, y, q.C, q.S, q.Fire, q.Seed), 1.0));
            }

            private uint Sample(double x, double y, double c, double s, uint[] fire, int seed)
            {
                double dy = y - muzzleY;
                double along = x * c + dy * s, across = -x * s + dy * c;
                double depth = 1.6 - Sqrt((along - 0.5) * (along - 0.5) + across * across);
                bool hot = depth > 0.6, warm = false;
                for (int i = 0; i < count; i++)
                {
                    ref readonly var lobe = ref lobes[i];
                    double u = (along - lobe.Offset) * lobe.Cosine + across * lobe.Sine;
                    if (u < -1.5 || u > lobe.Length + 1) continue;
                    double v = Abs(-(along - lobe.Offset) * lobe.Sine + across * lobe.Cosine);
                    double k = Max(0, u) / lobe.Length;
                    double radius = lobe.Width * Pow(Max(0, 1 - k), 0.8) * Min(1, 0.45 + k * 3);
                    depth = Max(depth, radius - v);
                    if (u < lobe.Length * lobe.Core && v <= radius * 0.5) hot = true;
                    if (radius - v > radius * 0.4) warm = true;
                }
                int cell = (int)Floor(x) * 73 + (int)Floor(y) * 151;
                depth += (PixelFxRandom.At(cell, seed) - 0.5) * 0.5 * Min(1, extent / 14);
                if (depth < -0.85) return 0;
                if (depth < 0) return fire[first ? 3 : 2];
                if (hot) return first ? White : fire[7];
                return warm ? fire[first ? 7 : 6] : fire[first ? 6 : 4];
            }
        }
    }
}
