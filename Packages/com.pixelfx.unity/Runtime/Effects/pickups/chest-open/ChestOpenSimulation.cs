using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 pickups/chest-open.js. See NOTICE.txt.
    internal sealed partial class ChestOpenEffect
    {
        private const double Open = 0.8, Collect = 2.55, Dissolve = 3.3;
        private static readonly (double start, double scale)[] Rattles = { (0.1, 0.4), (0.32, 0.62), (0.5, 0.8), (0.64, 1) };
        private static readonly uint Dust = Hex(0x5e5068);
        private readonly (double angle, double length, double width, double delay, double frequency, double phase)[] rays =
            new (double, double, double, double, double, double)[9];
        private readonly (double x, double y, double start)[] rings = new (double, double, double)[4];
        private readonly (int x, int y, uint ink, double start, bool mote)[] bits = new (int, int, uint, double, bool)[40 * 44];
        private readonly Loot[] loot;
        private readonly int[] order;
        private readonly GoldDust dust;
        private int ringCount, bitCount;
        private bool opened, dissolved;

        // The last motes have their own spark ramp, but consume the same random sequence as the loot.
        private sealed class GoldDust : ExplosionParticles
        {
            internal GoldDust(int seed, uint[] c) : base(seed, default, 0, (c[5], c[5], c[4], c[3]), false) { }

            protected override void ResetEmission() => particles.Clear();

            internal void Release(int x, int y, uint color, ref PixelFxRandom stream)
            {
                random = stream;
                Spawn(Kind.Ember, x + 0.5, y + 0.5, random.Range(-28, 28), -random.Range(14, 50),
                    random.Range(0.4, 0.8), color, random.Range(0.5, 1.1));
                stream = random;
            }

            internal void Draw(PixelPainter p) => DrawParticles(p);
        }

        protected override void ResetEmission()
        {
            ringCount = bitCount = 0;
            opened = dissolved = false;
            lights.Reset();
            dust?.Advance(0);
            for (int i = 0; i < rays.Length; i++)
            {
                double u = i / 8.0 * 2 - 1;
                rays[i] = (u * 1.05 + Range(-0.06, 0.06), Range(46, 64) * (1.2 - 0.4 * Abs(u)),
                    Range(0.035, 0.08), Range(0, 0.06), Range(5, 10), Range(0, Tau));
            }
            int coins = loot.Length - Gems.Length;
            for (int i = 0; i < loot.Length; i++)
            {
                double angle = (i % 2 == 1 ? 1 : -1) * Range(0.1, 0.5), speed = Range(190, 270);
                loot[i] = new Loot
                {
                    Gem = i >= coins ? Gems[i - coins] : null, X = Range(-7, 7), Y = -12,
                    Vx = Sin(angle) * speed, Vy = -Cos(angle) * speed, Start = Open + 0.03 + Range(0, 0.2),
                    Radius = i >= coins ? 2.6 : 3, Axis = Range(-0.6, 0.6), Spin = Range(0, Tau),
                    SpinRate = Side() * Range(14, 24), Phase = Range(0, 1)
                };
                // Schedule from outside in without reordering the draw or collision stream.
                int j = i;
                while (j > 0 && Abs(loot[order[j - 1]].Vx) < Abs(loot[i].Vx))
                {
                    order[j] = order[j - 1];
                    j--;
                }
                order[j] = i;
            }
            for (int i = 0; i < order.Length; i++) loot[order[i]].Pop = Collect + i * 0.04 + Range(0, 0.02);
        }

        protected override void Emit()
        {
            if (full && time < Open + Step) Anticipate();
            if (!opened && time >= Open)
            {
                opened = true;
                lights.Add(0, -18, 64, colors[5], 0.45, 0.7);
                lights.Add(0, -16, 22, White, 0.35, 0.1);
                if (full) Burst();
            }
            if (full && time > Open && time < Collect)
            {
                if (Chance(0.22)) Spawn(Kind.Ember, Range(-9, 9), -13, Range(-12, 12), -Range(25, 60),
                    Range(0.8, 1.5), colors[5], Range(0.8, 1.6));
                if (Chance(0.12))
                {
                    double a = Range(-1, 1), d = Range(10, 40);
                    Spawn(Kind.Star, Sin(a) * d, -12 - Cos(a) * d, 0, -Range(4, 12),
                        Range(0.3, 0.7), Chance(0.5) ? White : colors[6], Range(0.5, 2));
                }
            }
            for (int i = 0; i < loot.Length; i++) Move(ref loot[i]);
            if (!dissolved && time >= Dissolve) BreakApart();
            if (full && dissolved)
                for (int i = 0; i < bitCount; i++)
                {
                    ref var b = ref bits[i];
                    if (!b.mote || time < b.start) continue;
                    b.mote = false;
                    dust.Release(b.x, b.y, colors[5], ref random);
                }
        }

        protected override double DustOpacity(double life) => PixelFxFalloff.Power(life, 1.3) * 0.7;

        protected override void AfterParticles()
        {
            dust?.Advance(time);
            lights.Update(Step);
        }

        private void Anticipate()
        {
            foreach (var bump in Rattles)
            {
                if (bump.scale <= 0.5 || time - Step >= bump.start + 0.05 || time < bump.start + 0.05) continue;
                for (int i = 0; i < 4; i++)
                {
                    int s = i % 2 == 1 ? 1 : -1;
                    Spawn(Kind.Dust, s * Range(9, 13), -1, s * Range(20, 50), -Range(2, 8),
                        Range(0.3, 0.5), Dust, Range(1.2, 2.2) * bump.scale);
                }
            }
            if (time >= Open || !Chance(Inner() * 0.08)) return;
            double x = Range(-11, 11);
            Spawn(Kind.Star, x, -10, x * 1.5, -Range(8, 30), Range(0.3, 0.6),
                Chance(0.5) ? colors[6] : colors[5], Range(0.4, 1.2));
        }

        private void Burst()
        {
            for (int i = 0; i < 7; i++)
            {
                double a = -PI / 2 + Range(-1.1, 1.1), speed = Range(120, 260);
                Spawn(Kind.Spark, Range(-8, 8), -13, Cos(a) * speed, Sin(a) * speed, Range(0.12, 0.26));
            }
            for (int i = 0; i < 8; i++)
            {
                int s = Side();
                Spawn(Kind.Dust, s * Range(10, 14), -1, s * Range(30, 80), -Range(2, 10),
                    Range(0.4, 0.7), Dust, Range(1.6, 3));
            }
        }

        private void Move(ref Loot it)
        {
            if (it.Gone || time < it.Start) return;
            if (time >= it.Pop + 0.13)
            {
                it.Gone = true;
                double y = it.Y - 6;
                if (it.Gem != null) rings[ringCount++] = (it.X, y, time);
                lights.Add(it.X, y, 18, it.Gem == null ? colors[5] : it.Gem[4], 0.65, 0.25);
                if (full)
                    for (int i = 0; i < 4; i++)
                    {
                        double a = Range(0, Tau), speed = Range(25, 55);
                        Spawn(Kind.Star, it.X, y, Cos(a) * speed - it.X * 0.25, Sin(a) * speed - 20,
                            Range(0.3, 0.55), i == 0 ? White : it.Gem == null ? colors[6] : it.Gem[5], Range(0.6, 1.5));
                    }
                return;
            }
            if (it.Rest)
            {
                it.Settle += Step;
                it.Vx -= it.Vx * 9 * Step;
                it.X = Max(-74, Min(74, it.X + it.Vx * Step));
                return;
            }
            it.Vy += Gravity * Step;
            it.X += it.Vx * Step;
            if (Abs(it.X) > 74)
            {
                it.X = Sign(it.X) * 74;
                it.Vx *= -0.3;
            }
            it.Y += it.Vy * Step;
            it.Spin += it.SpinRate * Step;
            if (it.Y + it.Radius < -0.5 || it.Vy <= 0) return;
            it.Y = -0.5 - it.Radius;
            if (it.Vy <= 110)
            {
                it.Rest = true;
                it.Vy = 0;
                return;
            }
            if (full) Spawn(Kind.Dust, it.X, -1, Range(-20, 20), -Range(4, 12), Range(0.25, 0.45), Dust, Range(1, 1.8));
            if (it.Vy > 220)
            {
                if (full)
                    for (int i = 0; i < 2; i++)
                        Spawn(Kind.Spark, it.X, -1, Range(-90, 90), -Range(60, 140), Range(0.1, 0.22));
                lights.Add(it.X, -2, 9, colors[5], 0.5, 0.12);
            }
            it.Vy *= -0.42;
            it.Vx *= 0.5;
            it.SpinRate *= 0.55;
        }

        private void BreakApart()
        {
            dissolved = true;
            lights.Add(0, -12, 40, colors[5], 0.5, 0.6);
            PaintChest(LidAngle(0), 0.3);
            int top = 0;
            for (int y = -32; y < 12; y++)
            for (int x = -20; x < 20; x++)
            {
                uint ink = chest[x, y];
                if (ink == 0) continue;
                if (bitCount == 0) top = y;
                double start = Dissolve + (y - top) / (double)-top * 0.32 + PixelFxRandom.At(x, y, 21) * 0.05;
                // JS compares unsigned frame pixels to signed palette values. Even the outline emits gold.
                bits[bitCount++] = (x, y, ink, start, PixelFxRandom.At(x, y, 23) < 0.14);
            }
        }
    }
}
