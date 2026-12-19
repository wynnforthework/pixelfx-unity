using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/star-fall.js. See NOTICE.txt.
    internal sealed partial class StarFallEffect
    {
        private struct Star
        {
            internal double X, Y, StartX, StartY, Start, Duration, Phase, Hit;
            internal bool Big;

            internal (double x, double y, double progress) Position(double t)
            {
                double q = Unit((t - Start) / Duration), distance = q * (0.35 + 0.65 * q);
                return (StartX + (X - StartX) * distance, StartY + (Y - StartY) * distance, q);
            }
        }

        private sealed class Simulation : ExplosionParticles
        {
            internal readonly Star[] Stars = new Star[11];
            internal readonly int[] Hits = new int[11];
            internal int Count { get; private set; }
            internal double Time => time;
            private readonly TransitionLights lights = new TransitionLights();
            private readonly uint[] palette;
            private readonly bool detailed;

            internal Simulation(int seed, uint[] c, bool full) : base(seed, default, 0, (White, c[6], c[5], c[4]))
            {
                palette = c;
                detailed = full;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                lights.Reset();
                Count = 0;
                for (int i = 0; i < Stars.Length; i++)
                    Stars[i].X = -46 + (i + random.Range(0.2, 0.8)) * 2 * 46 / Stars.Length;
                for (int i = Stars.Length - 1; i > 0; i--)
                {
                    int j = (int)random.Range(0, i + 1);
                    (Stars[i].X, Stars[j].X) = (Stars[j].X, Stars[i].X);
                }
                for (int i = 0; i < Stars.Length; i++)
                {
                    double x = Stars[i].X, y = random.Range(-3, 2), height = 124 * random.Range(0.85, 1);
                    Stars[i] = new Star
                    {
                        X = x, Y = y, StartX = x - height * 0.38, StartY = y - height,
                        Start = 0.04 + i * 0.105 + random.Range(0, 0.05), Duration = random.Range(0.3, 0.4),
                        Big = Chance(0.35), Phase = random.Range(0, Tau)
                    };
                }
            }

            protected override void Emit()
            {
                for (int i = 0; i < Stars.Length; i++)
                {
                    ref var star = ref Stars[i];
                    if (time < star.Start || star.Hit > 0) continue;
                    var (x, y, q) = star.Position(time);
                    if (detailed && Chance(0.55)) TrailSpark(x, y);
                    if (q < 1) continue;
                    star.Hit = time;
                    // Two adjacent flights can finish in the opposite order.
                    Hits[Count++] = i;
                    Land(star.X, star.Y, star.Big);
                }
            }

            private void TrailSpark(double x, double y)
            {
                x += random.Range(-1.5, 1.5);
                y += random.Range(-1.5, 1.5);
                double vx = random.Range(-12, 12), vy = random.Range(-8, 4), life = random.Range(0.35, 0.7);
                int color = (int)random.Range(0, 3);
                Spawn(Kind.Star, x, y, vx, vy, life, color == 0 ? White : palette[7 - color],
                    Chance(0.7) ? random.Range(0.4, 0.9) : random.Range(1.2, 1.8));
            }

            private void Land(double x, double y, bool big)
            {
                lights.Add(x, y - 12, big ? 46 : 38, palette[5], 0.9, 0.32);
                lights.Add(x, y - 3, 16, White, 0.8, 0.08);
                if (!detailed) return;
                for (int i = 0; i < (big ? 14 : 9); i++)
                {
                    double a = -PI / 2 + random.Range(-1.35, 1.35), speed = random.Range(50, 150);
                    Spawn(Kind.Spark, x, Min(-1, y - 1), Cos(a) * speed, Sin(a) * speed, random.Range(0.2, 0.5));
                }
                for (int i = 0; i < 4; i++)
                    Spawn(Kind.Star, x + random.Range(-4, 4), y - random.Range(2, 8), random.Range(-15, 15),
                        -random.Range(10, 35), random.Range(0.4, 0.8), Chance(0.5) ? White : palette[6], random.Range(0.8, 2));
            }

            protected override void AfterParticles() => lights.Update(Step);

            internal void Draw(PixelPainter target)
            {
                if (detailed) DrawParticles(target);
                lights.Draw(target);
            }
        }
    }
}
