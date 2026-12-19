using static System.Math;
using static PixelFx.PixelPainter;

namespace PixelFx
{
    // Patch PixelFX 5294518 transitions/slash-wipe.js. Sprite Fusion slash, MIT. See NOTICE.txt.
    internal sealed partial class SlashWipeEffect
    {
        private sealed class Shower : ExplosionParticles
        {
            private readonly SlashWipeEffect cut;
            private readonly PixelFxRandom initial;
            private readonly TransitionLights lights = new TransitionLights();
            private double accumulator;
            private bool entered, tipped, split;
            internal double Time => time;

            internal Shower(SlashWipeEffect cut, PixelFxRandom rng, uint[] palette)
                : base(cut.seed, default, 0, (palette[8], palette[9], palette[10], palette[11]), false)
            {
                this.cut = cut;
                initial = rng;
                ResetEmission();
            }

            protected override void ResetEmission()
            {
                random = initial;
                accumulator = 0;
                entered = tipped = split = false;
                lights.Reset();
            }

            private double R(double a, double b) => random.Range(a, b);

            protected override void Emit()
            {
                double speed = Speed(time), edge = Edge(time);
                uint[] c = cut.colors;
                if (!entered && time >= Start)
                {
                    entered = true;
                    lights.Add(4, 4, 60, c[5], 0.6, 0.25);
                }
                if (cut.full)
                {
                    for (accumulator += speed * Step * 0.035; accumulator > 1; accumulator--)
                    {
                        double y = R(4, Height - 4), x = Cross(edge, y) - 1, angle = PI + R(-0.1, 0.6);
                        int count = (int)R(5, 11);
                        if (x < 0 || x >= Width) continue;
                        for (int i = 0; i < count; i++)
                        {
                            double a = angle + R(-0.75, 0.75), v = R(0.2, 1) * (140 + 0.22 * speed);
                            Spawn(Kind.Spark, x, y + R(-2, 2), Cos(a) * v, Sin(a) * v, R(0.15, 0.4));
                            if (Chance(0.4)) Spawn(Kind.Mote, x, y, Cos(a) * v * 0.45, Sin(a) * v * 0.45 - 20,
                                R(0.2, 0.5), Chance(0.5) ? c[6] : c[5], 0.7);
                        }
                        lights.Add(x, y, R(30, 46), c[5], 0.35, 0.14);
                    }
                }
                var from = cut.from;
                var to = cut.to;
                if (!tipped && time >= Cut + Travel)
                {
                    tipped = true;
                    if (cut.full)
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            double a = Atan2(cut.uy, cut.ux) + R(-0.5, 0.5), v = R(150, 400);
                            Spawn(Kind.Spark, to.X - cut.ux * 2, to.Y - cut.uy * 2, Cos(a) * v, Sin(a) * v, R(0.12, 0.35));
                        }
                        for (int i = 0; i < 18; i++)
                        {
                            double k = R(0.1, 1), x = from.X + (to.X - from.X) * k, y = from.Y + (to.Y - from.Y) * k;
                            int sign = Side();
                            double v = R(30, 100);
                            Spawn(Kind.Mote, x, y, sign * cut.nx * v + cut.ux * 20, sign * cut.ny * v - 10,
                                R(0.25, 0.55), Chance(0.5) ? c[5] : c[4], 0.6);
                        }
                    }
                    for (int i = 0; i < 5; i++)
                        lights.Add(from.X + (to.X - from.X) * (i + 0.5) / 5,
                            from.Y + (to.Y - from.Y) * (i + 0.5) / 5, 46, c[5], 0.45, 0.3);
                }
                if (!split && time >= Split)
                {
                    split = true;
                    if (cut.full)
                    {
                        for (int i = 0; i < 46; i++)
                        {
                            double k = R(0, 1), x = from.X + (to.X - from.X) * k, y = from.Y + (to.Y - from.Y) * k;
                            int sign = Side();
                            double v = R(80, 320), a = Atan2(sign * cut.ny, sign * cut.nx) + R(-0.7, 0.7);
                            Spawn(Kind.Spark, x, y, Cos(a) * v, Sin(a) * v, Min(R(0.15, 0.45), Period - 0.05 - time));
                        }
                    }
                    for (int i = 0; i < 6; i++)
                        lights.Add(from.X + (to.X - from.X) * (i + 0.5) / 6,
                            from.Y + (to.Y - from.Y) * (i + 0.5) / 6, 56, c[5], 0.5, 0.35);
                }
                lights.Update(Step);
            }

            internal void Draw(PixelPainter p)
            {
                DrawParticles(p);
                lights.Draw(p);
            }
        }
    }
}
