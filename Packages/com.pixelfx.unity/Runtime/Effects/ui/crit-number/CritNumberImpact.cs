using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class CritNumberEffect
    {
        private sealed class Impact : ExplosionParticles
        {
            private struct Shard
            {
                internal double X, Y, Vx, Vy, Life, Angle, Spin, Length;
                internal uint Color;
            }

            private readonly CritNumberEffect effect;
            private readonly PixelFxRandom initial;
            private readonly Shard[] shards = new Shard[10];
            internal readonly TransitionLights Lights = new TransitionLights();
            internal double Time => time;
            private bool slammed, stamped, tagGone, popped;

            internal Impact(CritNumberEffect effect, PixelFxRandom rng)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[5], effect.colors[3]), false)
            {
                this.effect = effect;
                initial = random = rng;
            }

            protected override void ResetEmission()
            {
                random = initial;
                slammed = stamped = tagGone = popped = false;
                System.Array.Clear(shards, 0, shards.Length);
                Lights.Reset();
            }

            private static double Reach(double v, double d) => v <= d * 2.2 ? 9 : -Log(1 - d * 2.2 / v) / 2.2;

            protected override void Emit()
            {
                var c = effect.colors;
                double remaining = Period - 0.05 - time;
                if (!slammed)
                {
                    slammed = true;
                    Lights.Add(0, 0, 70, White, 0.9, 0.16);
                    Lights.Add(0, 0, 60, c[4], 0.45, 0.5);
                    if (effect.full) Slam();
                }
                if (!stamped && time >= 0.09)
                {
                    stamped = true;
                    Lights.Add(-4, -20, 30, c[6], 0.5, 0.2);
                    if (effect.full) for (int i = 0; i < 6; i++)
                        Spawn(Kind.Star, -4 + random.Range(-16, 16), -20 + random.Range(-4, 4), random.Range(-40, 40),
                            random.Range(-30, 10), random.Range(0.2, 0.4), c[6], random.Range(0.5, 1.4));
                }
                if (!tagGone && time >= TagOut)
                {
                    tagGone = true;
                    if (effect.full) for (int i = 0; i < 6; i++)
                        Spawn(Kind.Star, -10 + random.Range(-16, 16), -14 + random.Range(-5, 5), random.Range(-50, 50),
                            -random.Range(10, 60), Min(random.Range(0.25, 0.4), remaining), Chance(0.5) ? c[7] : c[6], i == 0 ? 1.6 : 0.6);
                }
                if (effect.full && time > 0.3 && time < Fold - 0.1 && Chance(0.07))
                {
                    double a = random.Range(0, Tau), v = random.Range(70, 150);
                    Spawn(Kind.Spark, Cos(a) * 30 * Stretch, Sin(a) * 30, Cos(a) * v, Sin(a) * v - 30, Min(random.Range(0.12, 0.26), Reach(v, 14)));
                }
                if (effect.full && time > 0.12 && time < Fold && Chance(0.16))
                {
                    double a = random.Range(0, Tau), r = random.Range(14, 28);
                    Spawn(Kind.Ember, Cos(a) * r * Stretch, Sin(a) * r, random.Range(-10, 10), -random.Range(15, 40),
                        Min(random.Range(0.5, 0.9), remaining), c[5], random.Range(1, 2));
                }
                if (!popped && time >= Pop + 0.05)
                {
                    popped = true;
                    Lights.Add(0, 0, 44, c[6], 0.7, 0.25);
                    if (effect.full) Release(remaining);
                }
                if (effect.full) for (int i = 0; i < shards.Length; i++)
                {
                    ref var b = ref shards[i];
                    if ((b.Life -= Step) <= 0) continue;
                    b.Vy += Gravity * 0.35 * Step;
                    b.Vx -= b.Vx * 1.6 * Step;
                    b.Vy -= b.Vy * 1.6 * Step;
                    b.X += b.Vx * Step;
                    b.Y += b.Vy * Step;
                    b.Angle += b.Spin * Step;
                }
                Lights.Update(Step);
            }

            private void Slam()
            {
                for (int i = 0; i < 30; i++)
                {
                    double a = random.Range(0, Tau), v = random.Range(140, 300);
                    Spawn(Kind.Spark, Cos(a) * 8, Sin(a) * 6, Cos(a) * v * 1.15, Sin(a) * v - 40,
                        Min(random.Range(0.12, 0.32), Reach(v * 1.15, 40)));
                }
                for (int i = 0; i < shards.Length; i++)
                {
                    double a = random.Range(0, Tau), v = random.Range(90, 170);
                    shards[i] = new Shard
                    {
                        X = Cos(a) * 10, Y = Sin(a) * 7, Vx = Cos(a) * v * 1.15, Vy = Sin(a) * v - 60,
                        Life = random.Range(0.3, 0.5), Angle = random.Range(0, Tau), Spin = random.Range(-24, 24),
                        Length = random.Range(2, 3.5), Color = effect.colors[7 - (int)random.Range(0, 3)],
                    };
                }
            }

            private void Release(double remaining)
            {
                for (int i = 0; i < 14; i++)
                {
                    double a = i / 14.0 * Tau + random.Range(-0.15, 0.15), v = random.Range(60, 130);
                    Spawn(Kind.Star, Cos(a) * 10 * Stretch, Sin(a) * 7, Cos(a) * v * Stretch, Sin(a) * v - 10,
                        Min(random.Range(0.3, 0.42), remaining), effect.colors[7 - (int)random.Range(0, 3)],
                        i % 3 != 0 ? 0.6 : random.Range(1.3, 2.2));
                }
                for (int i = 0; i < 8; i++)
                {
                    double a = random.Range(0, Tau), v = random.Range(120, 240);
                    Spawn(Kind.Spark, Cos(a) * 6, Sin(a) * 4, Cos(a) * v, Sin(a) * v - 30,
                        Min(random.Range(0.15, 0.3), Min(remaining, Reach(v, 40))));
                }
            }

            internal void Draw(PixelPainter p)
            {
                foreach (var b in shards)
                {
                    if (b.Life <= 0) continue;
                    double ca = Cos(b.Angle), sa = Sin(b.Angle);
                    for (double d = -b.Length / 2; d <= b.Length / 2; d += 0.5)
                        p.Dot(b.X + ca * d, b.Y + sa * d, d > b.Length / 2 - 0.6 ? White : b.Color, Min(1, b.Life / 0.4));
                }
                DrawParticles(p);
            }
        }
    }
}
