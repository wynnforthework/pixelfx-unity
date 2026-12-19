using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/vine-whip.js. See NOTICE.txt.
    internal sealed partial class VineWhipEffect
    {
        private struct Leaf
        {
            internal double X, Y, Vx, Vy, Angle, Spin, Flip, Roll, Life;
        }

        private readonly Leaf[] leaves = new Leaf[4];
        private readonly (double x, double start, double width)[] spots = new (double, double, double)[18];
        private readonly NatureDrops drops;
        private readonly NatureStone facets;
        private readonly (double X, double Y)[][] shapes;
        private readonly int[] corners = new int[9];
        private readonly uint[] soil = new uint[8], sap = new uint[8];
        private int chipCount, spotCount;
        private bool burst, cracked, sunk;

        protected override void ResetEmission()
        {
            lights.Reset();
            drops?.Clear();
            burst = cracked = sunk = false;
            chipCount = spotCount = 0;
            Array.Clear(leaves, 0, leaves.Length);
        }

        protected override double DustOpacity(double life) => PixelFxFalloff.Power(life, 1.3) * 0.7;

        private void Land(double x, double size) => spots[spotCount++] = (x, time, size * 0.7 + Range(0.2, 1));

        private void Dirt(int count, double scale)
        {
            for (int i = 0; i < count; i++)
            {
                double a = -PI / 2 + Range(-1.2, 1.2), v = Range(60, 200) * scale;
                ref var c = ref rocks[chipCount];
                c = new Rock { X = Range(-3, 3), Y = -1, Vx = Cos(a) * v, Vy = Sin(a) * v, Angle = Range(0, Tau),
                    Spin = Range(-15, 15), Size = Range(1.4, 2.6) };
                corners[chipCount] = NatureStone.Shape(ref random, shapes[chipCount]);
                c.Life = Min(Range(0.6, 0.9), Period - 0.05 - time);
                chipCount++;
            }
            for (int i = 0; i < count * 3; i++)
            {
                double a = -PI / 2 + Range(-1, 1), v = Range(50, 200) * scale;
                Spawn(Kind.Grit, Range(-3, 3), -1, Cos(a) * v, Sin(a) * v, Min(Range(0.5, 0.9), Period - 0.05 - time),
                    soil[5 - Integer(0, 2)], Chance(0.3) ? 2 : 1);
            }
            for (int i = 0; i < count; i++)
                Spawn(Kind.Dust, Range(-4, 4), -Range(0, 3), Side() * Range(15, 60), -Range(4, 20),
                    Min(Range(0.4, 0.8), Period - 0.05 - time), soil[5], Range(2, 4));
        }

        protected override void Emit()
        {
            if (!burst && full)
            {
                burst = true;
                Dirt(6, 1);
            }
            if (!cracked && time >= Crack)
            {
                cracked = true;
                Pose(time, history[0]);
                var tip = history[0][Segments];
                lights.Add(tip.x, tip.y, 22, White, 0.5, 0.08);
                lights.Add(tip.x, tip.y, 50, colors[5], 0.35, 0.4);
                if (full) Scatter(tip.x, tip.y);
            }
            if (!full) return;
            if (!sunk && time >= 1.08)
            {
                sunk = true;
                Dirt(3, 0.5);
            }
            drops.Update(Step);
            for (int i = 0; i < leaves.Length; i++)
            {
                ref var l = ref leaves[i];
                if (l.Life <= 0 || (l.Life -= Step) <= 0) continue;
                l.Vy += 160 * Step;
                l.Vx -= l.Vx * 2.5 * Step;
                l.Vy -= l.Vy * 2 * Step;
                l.X += l.Vx * Step + Sin(l.Flip) * 20 * Step;
                l.Y += l.Vy * Step;
                l.Angle += l.Spin * Step;
                l.Flip += l.Roll * Step;
            }
        }

        private void Scatter(double x, double y)
        {
            Pose(time - 0.01, history[1]);
            var previous = history[1][Segments];
            double vx = (x - previous.x) / 0.01, vy = (y - previous.y) / 0.01;
            double speed = Sqrt(vx * vx + vy * vy);
            if (speed == 0) speed = 1;
            for (int i = 0; i < 18; i++)
            {
                double a = Atan2(vy, vx) + Range(-0.7, 0.7), v = Range(80, 260);
                drops.Add(x, y, Cos(a) * v, Sin(a) * v - Range(0, 60), Chance(0.3) ? 2 : 1);
            }
            for (int i = 0; i < leaves.Length; i++)
                leaves[i] = new Leaf { X = x, Y = y, Vx = vx / speed * Range(40, 120) + Range(-30, 30),
                    Vy = Range(-90, -20), Angle = Range(0, Tau), Spin = Range(-12, 12), Flip = Range(0, Tau),
                    Roll = Range(8, 16), Life = Range(0.65, 0.8) };
            for (int i = 0; i < 8; i++)
                Spawn(Kind.Star, x + Range(-6, 6), y + Range(-6, 6), Range(-20, 20), Range(-20, 20),
                    Range(0.15, 0.35), colors[7], Range(0.6, 1.6));
        }

        protected override void AdvanceRocks()
        {
            for (int i = 0; i < chipCount; i++)
            {
                ref var c = ref rocks[i];
                if (c.Life <= 0 || (c.Life -= Step) <= 0) continue;
                c.Vy += Gravity * Step;
                c.X += c.Vx * Step;
                c.Y += c.Vy * Step;
                c.Angle += c.Spin * Step;
                if (c.Y <= 0) continue;
                c.Y = 0;
                c.Vy *= -0.3;
                c.Vx *= 0.6;
            }
        }
    }
}
