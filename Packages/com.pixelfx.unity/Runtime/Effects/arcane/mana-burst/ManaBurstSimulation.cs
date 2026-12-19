using System;
using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 arcane/mana-burst.js. See NOTICE.txt.
    internal sealed partial class ManaBurstEffect
    {
        private struct Rune
        {
            internal double X, Y, Vx, Vy, Pop, Phase, Burst;
        }

        private sealed class Simulation : ExplosionParticles
        {
            private readonly uint[] palette;
            private readonly bool detailed;
            private readonly TransitionLights lights = new TransitionLights();
            private bool released;
            internal readonly Rune[] Runes = new Rune[9];
            internal double Time => time;

            internal Simulation(int seed, uint[] c, bool full) : base(seed, default, 0, (White, c[6], c[5], c[4]))
            {
                palette = c;
                detailed = full;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                lights.Reset();
                released = false;
                for (int i = 0; i < Runes.Length; i++)
                {
                    double a = (double)i / Runes.Length * Tau + random.Range(-0.25, 0.25) - PI / 2;
                    double speed = random.Range(150, 210);
                    Runes[i] = new Rune
                    {
                        Y = CenterY, Vx = Cos(a) * speed, Vy = Sin(a) * speed * (Sin(a) > 0 ? 0.42 : 0.85),
                        Pop = Gather + 0.42 + i * 0.065 + random.Range(0, 0.05), Phase = random.Range(0, Tau)
                    };
                }
            }

            protected override void Emit()
            {
                if (detailed && time < Gather - 0.03)
                {
                    for (int i = 0; i < 2; i++)
                    {
                        double a = random.Range(0, Tau), d = random.Range(24, 52), life = random.Range(0.12, 0.18);
                        double speed = d * 3 / (Exp(3 * life) - 1), x = Cos(a) * d, y = Min(-2, CenterY + Sin(a) * d * 0.85);
                        double dy = CenterY - y, length = Sqrt(x * x + dy * dy);
                        if (length == 0) length = 1;
                        Spawn(Kind.Streak, x, y, -x / length * speed, dy / length * speed, life, Chance(0.5) ? palette[6] : palette[5]);
                    }
                }

                if (time < Gather) return;
                if (!released) Release();
                for (int i = 0; i < Runes.Length; i++)
                {
                    ref var rune = ref Runes[i];
                    if (rune.Burst > 0) continue;
                    rune.Vx -= rune.Vx * 4.2 * Step;
                    rune.Vy -= rune.Vy * 4.2 * Step + 8 * Step;
                    rune.X += rune.Vx * Step;
                    rune.Y += rune.Vy * Step;
                    if (detailed && Chance(0.35))
                        Spawn(Kind.Mote, rune.X + random.Range(-1.5, 1.5), rune.Y, rune.Vx * 0.2 + random.Range(-10, 10),
                            rune.Vy * 0.2 - random.Range(5, 25), random.Range(0.2, 0.4), palette[5], 0.5);
                    if (time < rune.Pop) continue;
                    rune.Burst = time;
                    Burst(rune.X, rune.Y);
                }
            }

            private void Release()
            {
                released = true;
                lights.Add(0, CenterY - 12, 96, palette[5], 1, 0.5);
                lights.Add(0, CenterY, 40, White, 0.9, 0.1);
                if (!detailed) return;
                for (int i = 0; i < 96; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(100, 250);
                    var kind = Chance(0.65) ? Kind.Mote : Kind.Star;
                    double life = random.Range(0.25, 0.55);
                    int index = (int)random.Range(0, 3);
                    Spawn(kind, 0, CenterY, Cos(a) * speed, Sin(a) * speed * (Sin(a) > 0 ? 0.45 : 1), life,
                        index == 0 ? White : palette[7 - index], random.Range(0.8, 1.8));
                }
                for (int i = 0; i < 20; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(130, 280);
                    Spawn(Kind.Spark, 0, CenterY, Cos(a) * speed, Sin(a) * speed, random.Range(0.2, 0.45));
                }
            }

            private void Burst(double x, double y)
            {
                lights.Add(x, y, 34, palette[5], 0.9, 0.22);
                lights.Add(x, y, 12, White, 0.8, 0.06);
                if (!detailed) return;
                for (int i = 0; i < 9; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(70, 200);
                    Spawn(Kind.Spark, x, y, Cos(a) * speed, Sin(a) * speed - 40, random.Range(0.15, 0.4));
                }
                for (int i = 0; i < 5; i++)
                {
                    double a = random.Range(0, Tau), speed = random.Range(20, 80);
                    Spawn(i % 2 == 1 ? Kind.Star : Kind.Mote, x, y, Cos(a) * speed, Sin(a) * speed - 20,
                        random.Range(0.3, 0.6), Chance(0.5) ? White : palette[6], random.Range(0.8, 1.6));
                }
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
