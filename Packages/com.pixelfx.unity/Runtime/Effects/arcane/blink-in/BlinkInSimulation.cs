using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/blink-in.js. See NOTICE.txt.
    internal sealed partial class BlinkInEffect
    {
        private sealed class Simulation : BlinkSimulation
        {
            private struct Fragment
            {
                internal double X, Y, OffsetX, OffsetY, Start, End, Spin;
                internal uint Color;

                internal (double x, double y, double k) Position(double t)
                {
                    double k = Unit((t - Start) / (End - Start)), radius = 1 - OutCubic(k);
                    double angle = Spin * radius * 1.2, dx = Cos(angle), dy = Sin(angle);
                    return (X + (OffsetX * dx - OffsetY * dy) * radius,
                        Min(-1, Y + (OffsetX * dy + OffsetY * dx) * radius), k);
                }
            }

            private readonly Fragment[] fragments;
            private bool arrived;

            internal Simulation(int seed, uint[] colors, bool full) : base(seed, colors, full)
            {
                fragments = full ? new Fragment[230] : Array.Empty<Fragment>();
            }

            protected override void ResetEmission()
            {
                arrived = false;
                lights.Reset();
                for (int i = 0; i < fragments.Length; i++)
                {
                    double a = random.Range(0, Tau), d = random.Range(16, 46), y = top + random.Range(3, height - 2);
                    double dy = Sin(a) * d * 0.8 - 6;
                    if (y + dy > -2) dy = -Abs(dy) - 2;
                    fragments[i] = new Fragment
                    {
                        X = mx + random.Range(-1, 1), Y = y, OffsetX = Cos(a) * d, OffsetY = dy,
                        Start = random.Range(0, 0.1), End = Line + random.Range(-0.02, Grow),
                        Spin = random.Range(0.8, 1.8) * Side(), Color = PickColor()
                    };
                }
            }

            internal void Converge(PixelPainter target)
            {
                if (time > Line + Grow + 0.02) return;
                foreach (var bit in fragments)
                {
                    if (time < bit.Start || time > bit.End + 0.02) continue;
                    var (x, y, k) = bit.Position(time);
                    target.Dot(x, y, k > 0.75 ? White : bit.Color, Min(1, 0.35 + k * 2));
                    if (k > 0.55)
                    {
                        var last = bit.Position(time - 0.015);
                        target.Dot((x + last.x) / 2, (y + last.y) / 2, palette[5], 0.8);
                    }
                    if (k > 0.8) target.Glow(x, y, 3, palette[6], 0.3);
                }
            }

            protected override void Emit()
            {
                if (detailed && time < Line && Chance(0.6)) Gather();
                if (arrived || time < Arrival) return;
                arrived = true;
                lights.Add(mx, my - 6, 56, palette[5], 0.9, 0.35);
                lights.Add(mx, my, 24, White, 0.8, 0.1);
                if (!detailed) return;
                for (int i = 0; i < 30; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(35, 110);
                    Spawn(Chance(0.6) ? Kind.Star : Kind.Mote, mx, my, Cos(a) * speed, Sin(a) * speed * 0.7 - 30,
                        random.Range(0.4, 0.85), PickColor(), random.Range(0.6, 1.6));
                }
                for (int i = 0; i < 12; i++)
                {
                    int side = Side();
                    Spawn(Kind.Spark, mx + side * random.Range(2, 8), -1, side * random.Range(60, 180),
                        -random.Range(20, 110), random.Range(0.2, 0.45));
                }
            }
        }
    }
}
