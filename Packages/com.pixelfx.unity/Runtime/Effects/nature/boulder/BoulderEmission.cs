using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 nature/boulder.js. See NOTICE.txt.
    internal sealed partial class BoulderEffect
    {
        private readonly (double X, double Y)[][] fragments;
        private readonly int[] corners;
        private readonly uint dust, smoke;
        private bool thrown, hit;

        protected override void ResetEmission()
        {
            thrown = hit = false;
            lights.Reset();
            NatureStone.Shape(ref random, outline, 8);
        }

        protected override void Emit()
        {
            if (!thrown)
            {
                thrown = true;
                if (full)
                    for (int i = 0; i < 6; i++)
                        Spawn(Kind.Dust, StartX - Range(0, 6), StartY + Range(-4, 4), -Range(20, 70),
                            Range(-20, 20), Range(0.4, 0.7), dust, Range(2.5, 4.5));
                lights.Add(StartX, StartY, 30, White, 0.3, 0.1);
            }
            if (time < hitTime)
            {
                if (!full) return;
                var pos = Position();
                if (Chance(0.5))
                    Spawn(Kind.Dust, pos.x - Range(2, 6), pos.y + Range(-4, 4), -Range(10, 40), Range(-10, 10),
                        Range(0.3, 0.6), dust, Range(2, 3.5));
                if (Chance(0.12))
                    Spawn(Kind.Grit, pos.x + Range(-4, 4), pos.y + Range(-2, 4), SpeedX * 0.3,
                        Range(-40, 20), Range(0.6, 0.9), colors[Chance(0.5) ? 5 : 4], Chance(0.3) ? 2 : 1);
                return;
            }
            if (hit) return;
            hit = true;
            double y = -radius * 0.6;
            lights.Add(hitX, y, 36, White, 0.75, 0.1);
            lights.Add(hitX, y, 60, Hex(0xffb060), 0.45, 0.5);
            if (!full) return;

            for (int i = 0; i < rocks.Length; i++)
            {
                bool large = i < 9;
                double a = -PI / 2 + (large ? Range(-1.2, 1.1) : Range(-1.4, 1.4));
                double speed = large ? Range(100, 240) : Range(120, 280);
                rocks[i] = new Rock
                {
                    X = hitX + (large ? Range(-5, 5) : Range(-4, 4)),
                    Y = large ? y + Range(-5, 5) : y,
                    Vx = Cos(a) * speed + (large ? 30 : 25), Vy = Sin(a) * speed,
                    Life = large ? Range(1.3, 1.7) : Range(1.1, 1.5),
                    Angle = Range(0, Tau), Spin = large ? Range(-14, 14) : Range(-18, 18),
                    Size = large ? Range(2.8, 5.2) : Range(1.4, 2.6)
                };
                corners[i] = NatureStone.Shape(ref random, fragments[i]);
            }
            for (int i = 0; i < 60; i++)
            {
                double u = Range(-1, 1), a = -PI / 2 + u * 1.1, speed = Range(80, 300) * (1 - 0.3 * Abs(u));
                double life = Range(1, 1.8);
                int shade = Integer(0, 4);
                Spawn(Kind.Grit, hitX + u * 6, -1, Cos(a) * speed + 30, Sin(a) * speed, life,
                    colors[shade < 3 ? 6 - shade : 7 - shade], Chance(0.4) ? 2 : 1);
            }
            for (int i = 0; i < 12; i++)
            {
                double a = -PI / 2 + Range(-1.3, 1.3), speed = Range(150, 380);
                Spawn(Kind.Spark, hitX, y, Cos(a) * speed + 40, Sin(a) * speed, Range(0.15, 0.4));
            }
            for (int i = 0; i < 14; i++)
            {
                int side = Side();
                Spawn(Kind.Smoke, hitX + side * Range(2, 10), -Range(1, 5), side * Range(40, 140) + 10,
                    -Range(4, 20), Range(1.1, 1.8), Chance(0.5) ? dust : smoke, Range(4.5, 8), Range(0, 0.05), Flags.Big);
            }
            for (int i = 0; i < 6; i++)
                Spawn(Kind.Smoke, hitX + Range(-6, 6), -Range(4, 14), Range(-15, 25), -Range(30, 80),
                    Range(1.2, 1.8), dust, Range(6, 9), Range(0, 0.1), Flags.Big);
            for (int i = 0; i < 3; i++)
                Spawn(Kind.Star, hitX + Range(-8, 8), y + Range(-10, 4), 0, -4, Range(0.2, 0.4), colors[7], Range(1, 2));
        }

        protected override void AdvanceRocks()
        {
            if (!hit) return;
            for (int i = 0; i < rocks.Length; i++)
            {
                ref var r = ref rocks[i];
                AdvanceRock(ref r, i < 9 ? 0.7 : 0.8, i < 9 ? 0.35 : 0.3);
                if (!r.Rest || r.Dusted || r.Life <= 0) continue;
                r.Dusted = true;
                for (int j = 0; j < 2; j++)
                    Spawn(Kind.Dust, r.X + Range(-1.5, 1.5), -0.5, Side() * Range(8, 35), -Range(2, 12),
                        Min(Range(0.3, 0.6), Period - 0.05 - time), smoke, Range(1.3, 2.6));
            }
        }
    }
}
