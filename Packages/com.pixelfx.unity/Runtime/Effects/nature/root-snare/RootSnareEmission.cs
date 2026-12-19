using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/root-snare.js. See NOTICE.txt.
    internal sealed partial class RootSnareEffect
    {
        private struct Chip
        {
            internal double X, Y, Vx, Vy, Angle, Spin, Size, Life;
            internal int Corners;
            internal (double x, double y)[] Points;
        }

        private readonly Chip[] chips;
        private int chipCount;
        private bool cinched, broken;

        protected override void ResetEmission()
        {
            chipCount = 0;
            cinched = broken = false;
            lights.Reset();
            for (int i = 0; i < roots.Length; i++)
            {
                roots[i] = new Root {
                    Start = i / 5.0 * Tau + Range(-0.3, 0.3), Direction = i % 2 == 1 ? 1 : -1,
                    Turns = Range(1.1, 1.6), Radius = Range(14, 19), Leg = Range(8, 10), Height = Range(13, 21),
                    At = 0.16 + i * 0.07 + Range(0, 0.04), First = Range(0.35, 0.55), Second = Range(0.6, 0.85)
                };
            }
            for (int i = 0; i < 2; i++)
            {
                double length = Range(18, 26), x = 0;
                int n = 1;
                while (Abs(x) < length)
                {
                    x += (i == 0 ? -1 : 1) * Range(2, 5);
                    cracks[i, n++] = (x, Integer(0, 2));
                }
                crackLengths[i] = n;
            }
        }

        protected override double DustOpacity(double life) => PixelFxFalloff.Power(life, 1.3) * 0.7;

        protected override void Emit()
        {
            if (full && time < 0.4 && Chance(0.3))
                Spawn(Kind.Grit, Side() * Range(4, 22), -1, Range(-20, 20), -Range(30, 90),
                    Range(0.5, 0.9), colors[Chance(0.5) ? 5 : 4]);

            for (int i = 0; i < roots.Length; i++)
            {
                ref var r = ref roots[i];
                if (r.Burst || time < r.At) continue;
                r.Burst = true;
                double x = Cos(r.Start) * r.Radius;
                if (full)
                {
                    for (int j = 0; j < 4; j++) ChipAt(x, -1, 0, true);
                    for (int j = 0; j < 3; j++)
                        Spawn(Kind.Dust, x, -1, Range(-25, 25), -Range(4, 18), Range(0.4, 0.8), colors[5], Range(2, 3.5));
                }
                lights.Add(x, -4, 20, colors[10], 0.35, 0.3);
            }
            if (!cinched && time >= Cinch)
            {
                cinched = true;
                lights.Add(0, -10, 40, colors[11], 0.5, 0.3);
                lights.Add(0, -10, 16, White, 0.4, 0.06);
                if (full)
                {
                    for (int i = 0; i < 8; i++)
                        Spawn(Kind.Dust, Range(-12, 12), -Range(0, 4), Side() * Range(20, 60), -Range(4, 14),
                            Range(0.5, 0.9), colors[5], Range(2, 3.5));
                    for (int i = 0; i < 6; i++)
                        Spawn(Kind.Star, Range(-9, 9), -Range(4, 20), 0, -4, Range(0.25, 0.5), colors[11],
                            Range(0.8, 1.8), Range(0, 0.1));
                }
            }
            if (full && time > Cinch && time < Break && Chance(0.06))
                Spawn(Kind.Mote, Range(-9, 9), -Range(3, 18), Range(-6, 6), -Range(14, 30),
                    Range(0.5, 0.9), colors[11], 0.6);
            if (!broken && time >= Break)
            {
                broken = true;
                lights.Add(0, -10, 36, colors[10], 0.4, 0.25);
                if (full) Crumble();
            }
            for (int i = 0; i < chipCount; i++)
            {
                ref var c = ref chips[i];
                if (c.Life <= 0 || (c.Life -= Step) <= 0) continue;
                c.Vy += Gravity * Step;
                c.X += c.Vx * Step;
                c.Y += c.Vy * Step;
                c.Angle += c.Spin * Step;
                if (c.Y <= 0 || c.Vy <= 0) continue;
                c.Y = 0;
                if (c.Vy > 110)
                {
                    c.Vy *= -0.3;
                    c.Vx *= 0.5;
                }
                else c.Vy = c.Vx = c.Spin = 0;
            }
        }

        private void ChipAt(double x, double y, double width, bool rising)
        {
            ref var c = ref chips[chipCount++];
            c.X = x;
            c.Y = y;
            c.Vx = rising ? Range(-60, 60) : (x < 0 ? -1 : 1) * Range(25, 85) + x * 3;
            c.Vy = rising ? -Range(60, 160) : -Range(50, 150);
            c.Angle = Range(0, Tau);
            c.Spin = rising ? Range(-15, 15) : Range(-10, 10);
            c.Size = rising ? Range(1.2, 2) : Max(1.5, Min(3, width * 0.75));
            c.Corners = NatureStone.Shape(ref random, c.Points);
            c.Life = rising ? Range(0.6, 0.9) : Min(Range(0.7, 0.95), Period - 0.05 - time);
        }

        private void Crumble()
        {
            foreach (var r in roots)
            {
                Path(r, 1);
                for (int i = 2; i < Segments; i += 4)
                {
                    var q = points[i];
                    double y = Min(q.y, -1);
                    ChipAt(q.x, y, BarkWidth(q.s), false);
                    if (i % 10 == 2)
                        Spawn(Kind.Grit, q.x, y, Range(-40, 40), -Range(20, 80),
                            Min(Range(0.6, 0.9), Period - 0.05 - time), colors[4 - Integer(0, 2)], Chance(0.3) ? 2 : 1);
                }
            }
            for (int i = 0; i < 10; i++)
                Spawn(Kind.Smoke, Range(-12, 12), -Range(2, 16), Range(-25, 25), -Range(5, 20),
                    Min(Range(0.6, 0.9), Period - 0.05 - time), colors[5], Range(3, 5));
        }
    }
}
