using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/quake.js. See NOTICE.txt.
    internal sealed partial class QuakeEffect
    {
        private struct Slab
        {
            internal double X, Y, Vy, Size, Angle, Spin;
            internal int Side;
            internal bool Rest;
        }

        private static readonly double[] Jolts = { 0.06, 0.5, 0.92 };
        private readonly (double x, int depth)[] rift;
        private readonly Slab[] slabs;
        private readonly (double X, double Y)[][] fragments;
        private readonly int[] corners;
        private readonly uint dust, fine;
        private int pointCount, slabCount, chunkCount, jolt;

        protected override void ResetEmission()
        {
            pointCount = slabCount = chunkCount = jolt = 0;
            lights.Reset();
            for (double x = -reach; x <= reach; x += Range(2.5, 5))
                rift[pointCount++] = (x, Integer(0, 2));
            for (double x = -reach + 8; x < reach - 6; x += Range(12, 17))
                slabs[slabCount++] = new Slab { X = x + Range(-2, 2), Size = Range(4.5, 6), Side = Side(), Rest = true };
        }

        protected override void Emit()
        {
            while (jolt < Jolts.Length && time >= Jolts[jolt])
            {
                double k = 1 - jolt++ * 0.2, length = Opening + 10;
                lights.Add(0, -2, 60, colors[10], 0.5 * k, 0.5);
                lights.Add(0, -2, 26, White, 0.4 * k, 0.07);
                for (int i = 0; i < slabCount; i++)
                {
                    ref var slab = ref slabs[i];
                    double d = Abs(slab.X) / reach;
                    if (Abs(slab.X) > length || Chance(0.25 + d * 0.3)) continue;
                    slab.Rest = false;
                    slab.Vy = -Range(70, 170) * k * (1 - d * 0.5);
                    slab.Spin = slab.Side * Range(3, 8);
                }
                if (full) Eject(length, k);
            }

            if (full && time > Jolts[0] && time < Close && Chance(0.3))
            {
                double x = Range(-1, 1) * Opening;
                Spawn(Kind.Grit, x, -1, Range(-20, 20), -Range(20, 70), Range(0.5, 0.8), colors[Chance(0.5) ? 6 : 5]);
                if (Chance(0.3)) Spawn(Kind.Ember, x, -1, Range(-10, 10), -Range(20, 45),
                    Min(Range(0.6, 1.2), Period - 0.1 - time), colors[11]);
                if (Chance(0.25)) Spawn(Kind.Dust, x, -1, Range(-15, 15), -Range(4, 14), Range(0.5, 0.8), fine, Range(2, 3.5));
            }
            for (int i = 0; i < slabCount; i++)
            {
                ref var slab = ref slabs[i];
                if (slab.Rest) continue;
                slab.Vy += Gravity * Step;
                slab.Y += slab.Vy * Step;
                slab.Angle += slab.Spin * Step;
                if (slab.Y < 0 || slab.Vy <= 0) continue;
                slab.Y = 0;
                slab.Angle = Max(-0.45, Min(0.45, slab.Angle));
                if (slab.Vy > 160)
                {
                    slab.Vy *= -0.25;
                    slab.Spin *= -0.4;
                    continue;
                }
                slab.Rest = true;
                if (full)
                    for (int j = 0; j < 3; j++)
                        Spawn(Kind.Dust, slab.X + Range(-5, 5), -0.5, Side() * Range(10, 40), -Range(2, 12),
                            Range(0.4, 0.7), fine, Range(1.5, 3));
            }
        }

        private void Eject(double length, double k)
        {
            for (int i = 0; i < 70 * k; i++)
            {
                double x = Range(-length, length), a = -PI / 2 + Range(-0.6, 0.6), speed = Range(40, 200) * k;
                Spawn(Kind.Grit, x, -1, Cos(a) * speed, Sin(a) * speed, Range(0.6, 1.2),
                    colors[7 - Integer(0, 3)], Chance(0.35) ? 2 : 1);
            }
            for (int i = 0; i < 8 * k; i++)
            {
                double x = Range(-length, length) * 0.8, a = -PI / 2 + Range(-0.9, 0.9), speed = Range(100, 230) * k;
                rocks[chunkCount] = new Rock { X = x, Y = -2, Vx = Cos(a) * speed, Vy = Sin(a) * speed,
                    Life = Min(Range(1.1, 1.6), Period - 0.1 - time), Angle = Range(0, Tau),
                    Spin = Range(-14, 14), Size = Range(1.6, 3.2) };
                corners[chunkCount] = NatureStone.Shape(ref random, fragments[chunkCount]);
                chunkCount++;
            }
            for (int i = 0; i < 14 * k; i++)
                Spawn(Kind.Smoke, Range(-length, length) * 0.9, -Range(1, 4), Range(-40, 40), -Range(15, 55) * k,
                    Range(1, 1.7), Chance(0.5) ? dust : fine, Range(4, 7) * k, Range(0, 0.15), Flags.Big);
            for (int i = 0; i < 10 * k; i++)
            {
                double x = Range(-length, length) * 0.7, a = -PI / 2 + Range(-1, 1), speed = Range(120, 300);
                Spawn(Kind.Spark, x, -1, Cos(a) * speed, Sin(a) * speed, Range(0.12, 0.3));
            }
        }

        protected override double DustOpacity(double life) => PixelFxFalloff.Power(life, 1.3) * 0.7;

        protected override void AdvanceRocks()
        {
            for (int i = 0; i < chunkCount; i++)
            {
                ref var r = ref rocks[i];
                AdvanceRock(ref r, 0.5);
                if (!r.Rest || r.Dusted || r.Life <= 0) continue;
                r.Dusted = true;
                Spawn(Kind.Dust, r.X, -0.5, Side() * Range(8, 30), -Range(2, 10),
                    Min(Range(0.3, 0.6), Period - 0.1 - time), fine, Range(1.3, 2.4));
            }
        }
    }
}
