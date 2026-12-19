using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    internal sealed partial class CountdownEffect
    {
        // Separate spark ramps share one random sequence. The blue embers can outlive the last digit.
        private sealed class Fuse : ExplosionParticles
        {
            private readonly CountdownEffect effect;
            private readonly PixelFxRandom initial;
            private readonly Launch launch;
            internal readonly TransitionLights Lights = new TransitionLights();
            internal double Time => time;
            private int beat = -1;

            internal Fuse(CountdownEffect effect, PixelFxRandom rng)
                : base(effect.seed, default, 0, (effect.colors[7], effect.colors[6], effect.colors[5], effect.colors[3]), false)
            {
                this.effect = effect;
                initial = random = rng;
                launch = new Launch(effect, Lights);
            }

            protected override void ResetEmission()
            {
                random = initial;
                beat = -1;
                Lights.Reset();
                launch.Advance(0);
            }

            protected override void Emit()
            {
                if (time < effect.go)
                {
                    int i = (int)Floor(time / Beat);
                    if (i != beat)
                    {
                        beat = i;
                        Lights.Add(0, 0, 54, effect.colors[5], 0.6, 0.35);
                        if (effect.full) for (int j = 0; j < 14; j++)
                        {
                            double a = j / 14.0 * Tau + random.Range(-0.1, 0.1), v = random.Range(90, 200);
                            Spawn(Kind.Spark, Cos(a) * 32, Sin(a) * 32, Cos(a) * v, Sin(a) * v, Min(random.Range(0.12, 0.3), Reach(v, 26)));
                        }
                    }
                    double f = 1 - Segment(time % Beat / Beat, 0.06, 0.97), head = Top + Tau * (1 - f);
                    if (effect.full && f > 0.01 && f < 0.99 && Chance(0.7))
                    {
                        double ca = Cos(head), sa = Sin(head), outward = random.Range(-0.4, 1), v = random.Range(60, 150);
                        Spawn(Kind.Spark, ca * 30, sa * 30, (sa * 0.8 + ca * outward) * v,
                            (-ca * 0.8 + sa * outward) * v - 20, random.Range(0.12, 0.28));
                        if (Chance(0.15)) Spawn(Kind.Ember, ca * 30, sa * 30, ca * random.Range(5, 20),
                            sa * random.Range(5, 20), random.Range(0.4, 0.8), effect.colors[5]);
                    }
                }
                launch.Tick(time, ref random);
                Lights.Update(Step);
            }

            internal void Draw(PixelPainter p)
            {
                DrawParticles(p);
                launch.Draw(p);
                Lights.Draw(p);
            }
        }

        private sealed class Launch : ExplosionParticles
        {
            private readonly CountdownEffect effect;
            private readonly TransitionLights lights;
            private bool started, popped;

            internal Launch(CountdownEffect effect, TransitionLights lights)
                : base(effect.seed, default, 0, (effect.colors[15], effect.colors[14], effect.colors[13], effect.colors[11]), false)
            {
                this.effect = effect;
                this.lights = lights;
            }

            internal void Tick(double t, ref PixelFxRandom rng)
            {
                random = rng;
                Advance(t);
                rng = random;
            }

            protected override void ResetEmission() => started = popped = false;

            protected override void Emit()
            {
                var c = effect.colors;
                if (!started && time >= effect.go)
                {
                    started = true;
                    lights.Add(0, 0, 70, White, 0.9, 0.18);
                    lights.Add(0, 0, 64, c[13], 0.7, 0.8);
                    if (effect.full)
                    {
                        for (int j = 0; j < 36; j++)
                        {
                            double a = random.Range(0, Tau), v = random.Range(120, 300);
                            Spawn(Kind.Spark, Cos(a) * 30, Sin(a) * 30, Cos(a) * v, Sin(a) * v - 40, Min(random.Range(0.18, 0.36), Reach(v, 24)));
                        }
                        for (int j = 0; j < 18; j++)
                        {
                            double a = random.Range(0, Tau), v = random.Range(30, 80), r = random.Range(10, 28);
                            Spawn(Kind.Star, Cos(a) * r, Sin(a) * r, Cos(a) * v, Sin(a) * v - 10, random.Range(0.5, 1),
                                c[15 - (int)random.Range(0, 3)], Chance(0.4) ? random.Range(1.5, 2.5) : 0.6);
                        }
                    }
                }
                if (effect.full && time > effect.go + 0.2 && time < effect.exit - 0.1 && Chance(0.12))
                {
                    double a = random.Range(0, Tau), r = random.Range(30, 46);
                    Spawn(Kind.Star, Cos(a) * r, Sin(a) * r * 0.8, 0, -random.Range(4, 12), random.Range(0.3, 0.6),
                        Chance(0.5) ? c[15] : c[14], Chance(0.3) ? 1.6 : 0.6);
                }
                if (popped || time < effect.exit + 0.05) return;
                popped = true;
                lights.Add(0, 0, 40, c[14], 0.6, 0.25);
                if (effect.full) for (int j = 0; j < 14; j++)
                {
                    double a = j / 14.0 * Tau + random.Range(-0.15, 0.15), v = random.Range(60, 130);
                    Spawn(Kind.Star, Cos(a) * 12, Sin(a) * 8, Cos(a) * v, Sin(a) * v * 0.8 - 10,
                        Min(random.Range(0.3, 0.45), Period - 0.05 - time), c[15 - (int)random.Range(0, 3)],
                        j % 3 != 0 ? 0.6 : random.Range(1.3, 2));
                }
            }

            internal void Draw(PixelPainter p) => DrawParticles(p);
        }

        private static double Reach(double speed, double distance) =>
            speed <= distance * 2.2 ? 9 : -Log(1 - distance * 2.2 / speed) / 2.2;
    }
}
